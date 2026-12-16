// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// The separation of the quantities that were formerly called in the experiment's reports by the one word
// "accuracy" and then by the one name "the share of improvement relative to the reference".
// One name for different denominators was exactly the logical error of the report: the reader
// thought they were seeing one quantity and was seeing another.
//
// The notation. A step of preference training t has pairs i. m[t,i] is the reward
// margin of a pair, w[t,i] is its normalised weight. In the trainer's vector path
// the weight of each pair is first limited from below by the value 0.01, and only then
// is the set of weights normalised to one.
//
// The quantities that must not be mixed:
//
//   R[t] is the share of the PAIRS of one step that improved relative to the reference:
//          R[t] = the sum over i of w[t,i] multiplied by the indicator m[t,i] > 0.
//          The unit of observation is a pair. This is what ONE receipt
//          of a trainer step really holds in its historical field.
//
//   S    is the share of STEPS whose mean weighted margin is positive:
//          S = the mean over t of the indicator "the sum over i of w[t,i]·m[t,i] is greater than zero".
//          The unit of observation is a step. This is what the active
//          builder of this file computes. The unambiguous name of the quantity in the report
//          schema is step_positive_mean_reward_margin_rate.
//
//   A    is the mean of the receipt shares: A = the mean over t of R[t].
//          The unit of observation is a step, but the measured indicator is taken from the level
//          of pairs. This is a third quantity, and it does not equal S.
//
// The counterexample that keeps this separation honest. One step, the pair margins
// [+1, −3], equal weights: R = 0.5, because one pair of two improved;
// the mean weighted margin equals −1, so the step is not counted as positive and
// S = 0. With the original weights [0, 1] the same step gives R = 0.01/1.01 and not 0.5,
// because the zero weight is first raised to 0.01 and only then normalised.
// A negative control with different signs inside a step is mandatory: with
// uniform signs inside a step S and A coincide by chance, and the substitution passes
// unnoticed. On the recorded numbers of experiment P02 exactly this happened: 0.750 in arm A
// and 1.000 in arm B coincided in both counts. The historical 0.750 and 1.000 stay
// with their own definitions; this file does not rewrite them.
//
// Besides them the report carries two more quantities: the share of the training pairs of the FINAL PANEL
// that moved relative to the reference, and the actual right answers of the ordinary
// consumer. The first four quantities are NOT the correctness of the answer: the model
// can improve relative to the reference on all the pairs and still not answer
// correctly even once.
//
// The name step_positive_mean_reward_margin_rate is a proposal for the experiment's REPORT schema.
// It does not rename the historical field of the trainer's receipt and does not change
// the written bytes of the readings already saved.
//
// This file is a pure summary of numbers already written: not one access to the model,
// not one update of the weights. It is compiled both into the host of the experiment and into the test project,
// so the check calls the active computation and not its own copy of the formula.
// The file belongs to the host of the experiment and goes under the relaxation for experiments: there is no
// product OperationResult here, a refusal is expressed by an exception, as in the whole host.

using System.Text.Json.Serialization; // Needed for the exact field names in the machine report.

namespace P0201Experiment;

/// <summary>One observation of the readout panel: what the model output and how confidently.</summary>
internal sealed record PanelObservation
{
    /// <summary>The identifying name of the panel row, for example T1 or E2.</summary>
    public required string RowId { get; init; }

    /// <summary>The right answer of the row: the sign "+" or "-".</summary>
    public required string Gold { get; init; }

    /// <summary>The answer that the model actually generated on this row.</summary>
    public required string Produced { get; init; }

    /// <summary>True if the row belongs to the training set and not to the held-out exam.</summary>
    public required bool TrainingRow { get; init; }

    /// <summary>The log-probability of the sign "+" on this row.</summary>
    public required double LogProbabilityOfPlus { get; init; }

    /// <summary>The log-probability of the sign "-" on this row.</summary>
    public required double LogProbabilityOfMinus { get; init; }
}

/// <summary>Three different indicators of one row computed from the same recorded numbers.</summary>
internal sealed record RowSeparation
{
    /// <summary>The identifying name of the panel row.</summary>
    [JsonPropertyName("row_id")] public required string RowId { get; init; }

    /// <summary>True if a preference training pair was really built from this row.</summary>
    [JsonPropertyName("preference_pair_row")] public required bool PreferencePairRow { get; init; }

    /// <summary>The preferred side of the row.</summary>
    [JsonPropertyName("chosen_side")] public required string ChosenSide { get; init; }

    /// <summary>The rejected side of the row.</summary>
    [JsonPropertyName("rejected_side")] public required string RejectedSide { get; init; }

    /// <summary>The difference of the log-probabilities of the sides in the reference: the preferred minus the rejected.</summary>
    [JsonPropertyName("reference_logp_difference")] public required double ReferenceLogProbabilityDifference { get; init; }

    /// <summary>The same difference in the trained policy.</summary>
    [JsonPropertyName("policy_logp_difference")] public required double PolicyLogProbabilityDifference { get; init; }

    /// <summary>The shift of the policy relative to the reference: the difference of the policy minus the difference of the reference.</summary>
    [JsonPropertyName("relative_shift_vs_reference")] public required double RelativeShiftVersusReference { get; init; }

    /// <summary>True when the shift of THIS PANEL PAIR relative to the reference is positive; the sign matches the sign of the reward margin, because beta is positive. The prefix "panel pair" stands in the name because the mean of this indicator over the panel pairs is one more separate quantity, equal neither to the share of steps with a positive mean margin nor to the mean of the receipt shares.</summary>
    [JsonPropertyName("panel_pair_reference_relative_improvement")] public required bool PanelPairReferenceRelativeImprovement { get; init; }

    /// <summary>True when the policy itself puts the preferred side above the rejected one.</summary>
    [JsonPropertyName("policy_preference_win")] public required bool PolicyPreferenceWin { get; init; }

    /// <summary>True when the generated answer matched the right answer of the row.</summary>
    [JsonPropertyName("generated_answer_correct")] public required bool GeneratedAnswerCorrect { get; init; }

    /// <summary>What the model actually output on this row.</summary>
    [JsonPropertyName("produced_answer")] public required string ProducedAnswer { get; init; }

    /// <summary>The right answer of this row.</summary>
    [JsonPropertyName("gold_answer")] public required string GoldAnswer { get; init; }
}

/// <summary>
/// The passport of one quantity of the report. Without all seven fields the reader cannot tell
/// the share of pairs from the share of steps and from the mean of the shares: exactly this was the logical
/// error of the experiment's former reports.
/// </summary>
internal sealed record MetricMeaning
{
    /// <summary>The unit of observation: a pair, a training step or a panel row.</summary>
    [JsonPropertyName("observation_unit")] public required string ObservationUnit { get; init; }

    /// <summary>The numerator in human words: what exactly is counted on top.</summary>
    [JsonPropertyName("numerator")] public required string Numerator { get; init; }

    /// <summary>The denominator in human words: what exactly one divides by.</summary>
    [JsonPropertyName("denominator")] public required string Denominator { get; init; }

    /// <summary>The weights: whether they take part and how exactly they are processed before the count.</summary>
    [JsonPropertyName("weights")] public required string Weights { get; init; }

    /// <summary>The aggregator: by which reduction the quantity is obtained from the observations.</summary>
    [JsonPropertyName("aggregator")] public required string Aggregator { get; init; }

    /// <summary>The phase: before this step's weight update or after it.</summary>
    [JsonPropertyName("phase")] public required string Phase { get; init; }

    /// <summary>The sources: where the numbers of this quantity are taken from.</summary>
    [JsonPropertyName("sources")] public required IReadOnlyList<string> Sources { get; init; }

    /// <summary>The human definition: which question this quantity answers.</summary>
    [JsonPropertyName("definition")] public required string Definition { get; init; }

    /// <summary>The human boundary: what this quantity is not.</summary>
    [JsonPropertyName("not_the_same_as")] public required string NotTheSameAs { get; init; }
}

/// <summary>A share with an open numerator, an open denominator and a full passport of its meaning.</summary>
internal sealed record RateReading
{
    /// <summary>The value of the share; with an empty denominator it stays empty and not zero.</summary>
    [JsonPropertyName("value")] public required double? Value { get; init; }

    /// <summary>The numerator: how many observations gave the indicator.</summary>
    [JsonPropertyName("numerator")] public required int Numerator { get; init; }

    /// <summary>The denominator: how many observations took part.</summary>
    [JsonPropertyName("denominator")] public required int Denominator { get; init; }

    /// <summary>The passport of the quantity: the unit of observation, the numerator, the denominator, the weights, the aggregator, the phase, the sources.</summary>
    [JsonPropertyName("meaning")] public required MetricMeaning Meaning { get; init; }
}

/// <summary>
/// The mean of shares already computed. It has no integer numerator: on top stands
/// the sum of the receipt shares and not a count of events. When there are no per-pair receipts,
/// the value stays unknown and is NOT restored from the mean margin.
/// </summary>
internal sealed record MeanOfRatesReading
{
    /// <summary>The value of the mean; empty when the original receipt shares are unknown.</summary>
    [JsonPropertyName("value")] public required double? Value { get; init; }

    /// <summary>True only when the mean is really computed from the passed receipts.</summary>
    [JsonPropertyName("value_known")] public required bool ValueKnown { get; init; }

    /// <summary>The human-readable reason why it is unknown; empty when the value is known.</summary>
    [JsonPropertyName("unknown_reason")] public required string? UnknownReason { get; init; }

    /// <summary>The sum of the receipt shares; empty together with the value.</summary>
    [JsonPropertyName("sum_of_step_rates")] public required double? SumOfStepRates { get; init; }

    /// <summary>How many step receipts took part in the mean.</summary>
    [JsonPropertyName("step_receipt_count")] public required int StepReceiptCount { get; init; }

    /// <summary>The passport of the quantity: the unit of observation, the numerator, the denominator, the weights, the aggregator, the phase, the sources.</summary>
    [JsonPropertyName("meaning")] public required MetricMeaning Meaning { get; init; }
}

/// <summary>The count of right answers with a list of the rows: without the list there is nothing to check the number by.</summary>
internal sealed record CountReading
{
    /// <summary>How many rows are answered correctly.</summary>
    [JsonPropertyName("correct")] public required int Correct { get; init; }

    /// <summary>How many rows there are in all in this part of the panel.</summary>
    [JsonPropertyName("total")] public required int Total { get; init; }

    /// <summary>The names of the rows answered correctly.</summary>
    [JsonPropertyName("correct_row_ids")] public required IReadOnlyList<string> CorrectRowIds { get; init; }

    /// <summary>The names of the rows answered incorrectly.</summary>
    [JsonPropertyName("incorrect_row_ids")] public required IReadOnlyList<string> IncorrectRowIds { get; init; }
}

/// <summary>The actual right answers of the ordinary consumer, laid out by the parts of the panel.</summary>
internal sealed record GeneratedCorrectnessReading
{
    /// <summary>The training rows of the panel.</summary>
    [JsonPropertyName("training_rows")] public required CountReading TrainingRows { get; init; }

    /// <summary>The held-out exam rows of the panel.</summary>
    [JsonPropertyName("exam_rows")] public required CountReading ExamRows { get; init; }

    /// <summary>The whole panel in full.</summary>
    [JsonPropertyName("all_rows")] public required CountReading AllRows { get; init; }

    /// <summary>The passport of the quantity: the unit of observation, the numerator, the denominator, the weights, the aggregator, the phase, the sources.</summary>
    [JsonPropertyName("meaning")] public required MetricMeaning Meaning { get; init; }
}

/// <summary>The relative gain with an explicit protection against a zero base and a change of sign.</summary>
internal sealed record RelativeGainReading
{
    /// <summary>What exactly is compared, in human language.</summary>
    [JsonPropertyName("compared_quantity")] public required string ComparedQuantity { get; init; }

    /// <summary>The original value taken as the base of the comparison.</summary>
    [JsonPropertyName("base_value")] public required double BaseValue { get; init; }

    /// <summary>The compared value.</summary>
    [JsonPropertyName("compared_value")] public required double ComparedValue { get; init; }

    /// <summary>The absolute difference: it is always defined.</summary>
    [JsonPropertyName("absolute_difference")] public required double AbsoluteDifference { get; init; }

    /// <summary>True only when the base allows the gain to be expressed in percent.</summary>
    [JsonPropertyName("relative_gain_defined")] public required bool RelativeGainDefined { get; init; }

    /// <summary>The gain in percent; it stays empty when the base does not allow it.</summary>
    [JsonPropertyName("relative_gain_percent")] public required double? RelativeGainPercent { get; init; }

    /// <summary>The human-readable reason why the percentage is given or not given.</summary>
    [JsonPropertyName("reason")] public required string Reason { get; init; }
}

/// <summary>
/// An explanatory note on the semantics of one step receipt: how the share of pairs of the step and the
/// mean weighted margin of the step are obtained from the pair margins and their original weights.
/// This is an explanation of semantics already written and not a second training path: the active
/// computation is performed by the preference trainer, here there is neither a model pass nor a gradient.
/// </summary>
internal sealed record StepAggregationExample
{
    /// <summary>The reward margins of this step's pairs in the original order.</summary>
    [JsonPropertyName("pair_margins")] public required IReadOnlyList<double> PairMargins { get; init; }

    /// <summary>The original pair weights before the lower cut-off and the normalisation.</summary>
    [JsonPropertyName("raw_pair_weights")] public required IReadOnlyList<double> RawPairWeights { get; init; }

    /// <summary>The same weights after the lower cut-off 0.01 and the normalisation to one.</summary>
    [JsonPropertyName("floored_normalised_weights")] public required IReadOnlyList<double> FlooredNormalisedWeights { get; init; }

    /// <summary>The share of this step's PAIRS with a positive margin: the quantity of one receipt.</summary>
    [JsonPropertyName("step_pair_improvement_rate")] public required double StepPairImprovementRate { get; init; }

    /// <summary>The mean weighted margin of this step: the quantity by whose sign the step is counted.</summary>
    [JsonPropertyName("step_mean_weighted_reward_margin")] public required double StepMeanWeightedRewardMargin { get; init; }

    /// <summary>True when the mean weighted margin of the step is strictly positive.</summary>
    [JsonPropertyName("step_counts_as_positive")] public required bool StepCountsAsPositive { get; init; }
}

/// <summary>The separated readings of one arm of the experiment.</summary>
internal sealed record ArmPreferenceSeparation
{
    /// <summary>The share of the arm's STEPS whose mean weighted reward margin is strictly positive. The unit of observation is a step. This is NOT the quantity of one receipt and NOT the mean of the receipt shares.</summary>
    [JsonPropertyName("step_positive_mean_reward_margin_rate")] public required RateReading StepPositiveMeanRewardMarginRate { get; init; }

    /// <summary>The mean of the receipt shares: first the share of PAIRS inside each step, then the mean of these shares over the steps. It stays unknown when the receipt shares are not passed.</summary>
    [JsonPropertyName("mean_of_step_pair_improvement_rates")] public required MeanOfRatesReading MeanOfStepPairImprovementRates { get; init; }

    /// <summary>The share of the training pairs of the FINAL PANEL that moved relative to the reference in the needed direction. The unit of observation is a panel pair, the denominator is different, so the name is different too.</summary>
    [JsonPropertyName("panel_pair_reference_relative_improvement_rate")] public required RateReading PanelPairReferenceRelativeImprovementRate { get; init; }

    /// <summary>The share of pairs where the policy itself puts the preferred side above the rejected one.</summary>
    [JsonPropertyName("policy_preference_win_rate")] public required RateReading PolicyPreferenceWinRate { get; init; }

    /// <summary>The actual right answers of the ordinary consumer.</summary>
    [JsonPropertyName("generated_answer_correctness")] public required GeneratedCorrectnessReading GeneratedAnswerCorrectness { get; init; }

    /// <summary>The per-row indicators from which the panel quantities are assembled.</summary>
    [JsonPropertyName("rows")] public required IReadOnlyList<RowSeparation> Rows { get; init; }

    /// <summary>A direct warning about the meaning of the reward margin.</summary>
    [JsonPropertyName("reward_margin_note")] public required string RewardMarginNote { get; init; }

    /// <summary>A direct warning about the different denominators of the neighbouring quantities of this same block.</summary>
    [JsonPropertyName("different_denominators_note")] public required string DifferentDenominatorsNote { get; init; }
}

/// <summary>
/// The common definitions of the metrics of the experiment's report. This record is assembled by one common
/// method that is called both by the experiment's host and by the check: otherwise not one check of the inner
/// builder catches an error of the outer writer.
/// </summary>
internal sealed record MetricDefinitions
{
    /// <summary>What the historical field of ONE receipt of a trainer step really holds.</summary>
    [JsonPropertyName("accuracy_field_in_step_metrics")] public required MetricMeaning AccuracyFieldInStepMetrics { get; init; }

    /// <summary>The share of steps with a positive mean weighted margin.</summary>
    [JsonPropertyName("step_positive_mean_reward_margin_rate")] public required MetricMeaning StepPositiveMeanRewardMarginRate { get; init; }

    /// <summary>The mean of the shares of the step receipts.</summary>
    [JsonPropertyName("mean_of_step_pair_improvement_rates")] public required MetricMeaning MeanOfStepPairImprovementRates { get; init; }

    /// <summary>The share of the training pairs of the final panel that moved relative to the reference.</summary>
    [JsonPropertyName("panel_pair_reference_relative_improvement_rate")] public required MetricMeaning PanelPairReferenceRelativeImprovementRate { get; init; }

    /// <summary>The share of pairs where the policy chooses the preferred side.</summary>
    [JsonPropertyName("policy_preference_win_rate")] public required MetricMeaning PolicyPreferenceWinRate { get; init; }

    /// <summary>The actual right answers of the ordinary consumer.</summary>
    [JsonPropertyName("generated_answer_correctness")] public required MetricMeaning GeneratedAnswerCorrectness { get; init; }

    /// <summary>The reward margin is not a norm and is not the strength of the gradient.</summary>
    [JsonPropertyName("reward_margin")] public required string RewardMargin { get; init; }

    /// <summary>A direct warning: the listed shares have different denominators.</summary>
    [JsonPropertyName("different_denominators_warning")] public required string DifferentDenominatorsWarning { get; init; }

    /// <summary>A worked counterexample on which the shares diverge.</summary>
    [JsonPropertyName("worked_counterexample")] public required string WorkedCounterexample { get; init; }

    /// <summary>The boundary of the name: the new name is proposed to the report schema and not to the written bytes.</summary>
    [JsonPropertyName("name_proposal_boundary")] public required string NameProposalBoundary { get; init; }

    /// <summary>The honest boundary of the edit itself: separating the captions is not an improvement of the training.</summary>
    [JsonPropertyName("signature_change_is_not_learning")] public required string SignatureChangeIsNotLearning { get; init; }
}

/// <summary>The active builder of the separated readings: pure arithmetic of the written numbers.</summary>
internal static class PreferenceSeparationReport
{
    /// <summary>The lower cut-off of a pair's weight in the vector path of the preference trainer.</summary>
    internal const double VectorPathPairWeightFloor = 0.01d;

    /// <summary>The common boundary for all the relative shares of this report.</summary>
    internal const string NotAnswerCorrectness =
        "это не доля правильных ответов: модель может улучшиться относительно эталона и всё равно отвечать неверно";

    /// <summary>A direct warning about the reward margin.</summary>
    internal const string RewardMarginNoteText =
        "запас вознаграждения — это сдвиг политики относительно эталона, а не норма и не сила градиента; соответствующая величина здесь не измерялась";

    /// <summary>A direct warning about the different denominators of the neighbouring quantities.</summary>
    internal const string DifferentDenominatorsWarningText =
        "у соседних долей этого отчёта РАЗНЫЕ знаменатели: доля пар одного шага, доля шагов плеча, среднее долей квитанций и доля пар конечной панели считаются по разным наборам наблюдений; одно имя на две такие величины недопустимо";

    /// <summary>A worked counterexample on which the shares must diverge.</summary>
    internal const string WorkedCounterexampleText =
        "один шаг с запасами пар [+1, −3] при равных весах даёт долю пар шага 0,5, а средний взвешенный запас −1, поэтому доля шагов с положительным средним запасом равна 0; при исходных весах [0, 1] тот же шаг даёт долю пар 0,01/1,01, потому что нулевой вес сначала поднимается до 0,01 и лишь затем нормируется";

    /// <summary>The boundary of the name: a proposal for the report schema and not a renaming of the written bytes.</summary>
    internal const string NameProposalBoundaryText =
        "имя step_positive_mean_reward_margin_rate предложено схеме отчёта этого опыта; историческое поле квитанции тренера и уже сохранённые байты показаний не переименовываются и не переписываются";

    /// <summary>The honest boundary of the edit itself.</summary>
    internal const string SignatureChangeIsNotLearningText =
        "разделение и переименование показателей меняет только подпись величин; обучающая формула не менялась, модель не перезапускалась и улучшением обучения это не является";

    /// <summary>The passport of the quantity of ONE receipt of a trainer step: the share of this step's PAIRS.</summary>
    internal static MetricMeaning StepReceiptPairImprovementMeaning => new()
    {
        ObservationUnit = "пара обучения предпочтению внутри одного шага", // The unit of observation is a pair, not a step.
        Numerator = "сумма нормированных весов тех пар шага, у которых запас вознаграждения строго больше нуля", // The numerator is weighted.
        Denominator = "сумма нормированных весов всех пар этого же шага, то есть единица после нормировки", // The denominator is the set of the step's pairs.
        Weights = "вес каждой пары сначала ограничивается снизу значением 0,01, и только потом набор весов нормируется на единицу; поэтому пара с нулевым весом вносит не ноль, а 0,01, делённое на сумму ограниченных снизу весов", // The weights are processed exactly this way.
        Aggregator = "взвешенное среднее признака «запас пары больше нуля» по парам ОДНОГО шага", // The aggregator is at the level of pairs.
        Phase = "до обновления весов этого шага: запасы считаются по состоянию политики перед вызовом оптимизатора данного шага", // The phase is clarified by the trainer's code.
        Sources = new[] { "историческое поле квитанции шага обучателя предпочтений", "11.DPO/Models/DpoMetrics.cs", "11.DPO/DpoTrainer.cs, векторный путь шага" }, // The sources of the number.
        Definition = "доля ПАР одного шага, улучшившихся относительно неизменного эталона", // The human definition.
        NotTheSameAs = "это НЕ доля шагов: одна квитанция описывает пары своего шага, а не набор шагов плеча; и это НЕ доля правильных ответов" // The main boundary that the former writer violated.
    };

    /// <summary>The passport of the share of STEPS with a positive mean weighted margin.</summary>
    internal static MetricMeaning StepPositiveMeanRewardMarginMeaning => new()
    {
        ObservationUnit = "шаг обучения предпочтению", // The unit of observation is a step.
        Numerator = "сколько шагов плеча имеют строго положительный средний взвешенный запас вознаграждения", // The numerator is a count of steps.
        Denominator = "сколько квитанций шагов всего записано у этого плеча", // The denominator is all the steps of the arm.
        Weights = "веса пар уже свёрнуты тренером внутрь среднего взвешенного запаса шага; на уровне шагов дополнительного взвешивания нет, все шаги равноправны", // Honestly: the weights went inside.
        Aggregator = "среднее по шагам признака «средний взвешенный запас шага больше нуля»", // The aggregator is at the level of steps.
        Phase = "каждый шаг даёт своё число до обновления весов этого шага; величина плеча складывается после всех его шагов", // The phase.
        Sources = new[] { "поле запаса вознаграждения в квитанциях шагов этого плеча", "experiments-v2/RP01-MICRO/P0201/results/attempt-0001/metrics.json" }, // The sources.
        Definition = "доля шагов обучения предпочтению, у которых средний взвешенный запас вознаграждения относительно неизменного эталона строго больше нуля", // The definition.
        NotTheSameAs = "это НЕ доля пар одного шага и НЕ среднее долей квитанций: у них другие знаменатели, и на шаге со смешанными знаками запасов числа расходятся; " + NotAnswerCorrectness // The boundaries.
    };

    /// <summary>The passport of the mean of the receipt shares.</summary>
    internal static MetricMeaning MeanOfStepPairImprovementRatesMeaning => new()
    {
        ObservationUnit = "шаг обучения предпочтению, но измеряемый признак берётся с уровня пар", // A mixed unit, named directly.
        Numerator = "сумма долей пар по всем квитанциям шагов; это сумма дробей, а не счёт событий", // The numerator is not an integer.
        Denominator = "сколько квитанций шагов участвовало в среднем", // The denominator is the number of receipts.
        Weights = "внутри шага действуют нормированные веса пар с нижней отсечкой 0,01; между шагами веса равны", // Two levels of weights.
        Aggregator = "обычное среднее по шагам уже готовых долей пар", // The aggregator.
        Phase = "каждая доля снята до обновления весов своего шага; среднее складывается после всех шагов плеча", // The phase.
        Sources = new[] { "историческое поле каждой квитанции шага обучателя предпочтений", "experiments-v2/RP01-MICRO/P0201/results/attempt-0001/metrics.json" }, // The sources.
        Definition = "среднее по шагам от доли ПАР каждого шага, улучшившихся относительно эталона", // The definition.
        NotTheSameAs = "это НЕ доля шагов с положительным средним запасом: совпадение этих двух чисел бывает только при однородных знаках запасов внутри каждого шага; восстанавливать эту величину из среднего запаса запрещено" // The boundary.
    };

    /// <summary>The passport of the share of the training pairs of the final panel.</summary>
    internal static MetricMeaning PanelPairImprovementMeaning => new()
    {
        ObservationUnit = "учебная пара конечной панели считывания", // The unit of observation is a panel pair.
        Numerator = "сколько учебных пар панели сдвинулись относительно эталона в сторону предпочитаемой стороны", // The numerator.
        Denominator = "сколько учебных пар объявлено на панели", // The denominator.
        Weights = "весов нет: все объявленные пары панели равноправны", // There are no weights, said directly.
        Aggregator = "обычная доля пар панели", // The aggregator.
        Phase = "после всех обновлений плеча: панель снимается в конце обучения и сравнивается с исходной сохранённой точкой старта", // The phase.
        Sources = new[] { "снятие панели до обучения как эталон", "снятие панели после обучения как политика", "описание отвергаемых сторон учебных пар опыта" }, // The sources.
        Definition = "доля учебных пар конечной панели, у которых политика сместилась в сторону предпочитаемой стороны сильнее, чем неизменный эталон", // The definition.
        NotTheSameAs = "это НЕ величина квитанций шагов: панель снимается один раз в конце, а квитанции описывают каждый шаг; " + NotAnswerCorrectness // The boundary.
    };

    /// <summary>The passport of the share of choosing the right side of a pair.</summary>
    internal static MetricMeaning PolicyPreferenceWinMeaning => new()
    {
        ObservationUnit = "учебная пара конечной панели считывания", // The unit of observation is a panel pair.
        Numerator = "сколько пар сама политика оценивает так, что предпочитаемая сторона вероятнее отвергаемой", // The numerator.
        Denominator = "сколько учебных пар объявлено на панели", // The denominator.
        Weights = "весов нет: все объявленные пары панели равноправны", // There are no weights.
        Aggregator = "обычная доля пар панели", // The aggregator.
        Phase = "после всех обновлений плеча, по конечному снятию панели", // The phase.
        Sources = new[] { "снятие панели после обучения", "описание отвергаемых сторон учебных пар опыта" }, // The sources.
        Definition = "доля учебных пар, у которых сама политика считает предпочитаемую сторону вероятнее отвергаемой", // The definition.
        NotTheSameAs = "это НЕ улучшение относительно эталона: сторону можно выиграть без сдвига и сдвинуться без выигрыша стороны; " + NotAnswerCorrectness // The boundary.
    };

    /// <summary>The passport of the actual correctness of the ordinary consumer's answers.</summary>
    internal static MetricMeaning GeneratedCorrectnessMeaning => new()
    {
        ObservationUnit = "строка панели считывания", // The unit of observation is a panel row.
        Numerator = "сколько строк панели обычный порождатель ответил верно", // The numerator.
        Denominator = "сколько строк в выбранной части панели: учебной, отложенной или всей", // The denominator.
        Weights = "весов нет: все строки панели равноправны", // There are no weights.
        Aggregator = "счёт строк вместе с перечнем верных и неверных имён", // The aggregator.
        Phase = "после всех обновлений плеча, по конечному снятию панели", // The phase.
        Sources = new[] { "порождённые ответы конечного снятия панели", "верные ответы строк панели опыта" }, // The sources.
        Definition = "сколько строк панели обычный порождатель ответил верно: числитель, знаменатель и перечень строк", // The definition.
        NotTheSameAs = "это единственная величина блока, которая действительно про правильность ответа; остальные доли ею не являются" // The boundary.
    };

    /// <summary>
    /// The single record of the metric definitions. It is assembled by one common method that
    /// is called both by the experiment's host and by the check: this way an error of the outer writer falls under
    /// the same assertions as the inner builder.
    /// </summary>
    internal static MetricDefinitions BuildMetricDefinitions() => new()
    {
        AccuracyFieldInStepMetrics = StepReceiptPairImprovementMeaning, // What one receipt really holds.
        StepPositiveMeanRewardMarginRate = StepPositiveMeanRewardMarginMeaning, // The share of steps with a positive mean margin.
        MeanOfStepPairImprovementRates = MeanOfStepPairImprovementRatesMeaning, // The mean of the receipt shares.
        PanelPairReferenceRelativeImprovementRate = PanelPairImprovementMeaning, // The share of pairs of the final panel.
        PolicyPreferenceWinRate = PolicyPreferenceWinMeaning, // The share of choosing the right side.
        GeneratedAnswerCorrectness = GeneratedCorrectnessMeaning, // The actual right answers.
        RewardMargin = RewardMarginNoteText, // The reward margin is not the norm of the gradient.
        DifferentDenominatorsWarning = DifferentDenominatorsWarningText, // The warning about different denominators.
        WorkedCounterexample = WorkedCounterexampleText, // The worked counterexample.
        NameProposalBoundary = NameProposalBoundaryText, // The boundary of the new name.
        SignatureChangeIsNotLearning = SignatureChangeIsNotLearningText // The honest boundary of the edit.
    };

    /// <summary>Assemble the separated quantities of one arm from the observations already written.</summary>
    /// <param name="referenceReadout">The panel capture of the unchanged reference.</param>
    /// <param name="policyReadout">The panel capture of the trained policy.</param>
    /// <param name="rejectedSideByRowId">The rejected sides of the declared training pairs.</param>
    /// <param name="stepRewardMargins">The mean weighted reward margins of all the steps of the arm.</param>
    /// <param name="stepPairImprovementRates">The shares of PAIRS of each step from the trainer's receipts; in their absence the mean of the shares stays unknown.</param>
    internal static ArmPreferenceSeparation Build(
        IReadOnlyList<PanelObservation> referenceReadout,
        IReadOnlyList<PanelObservation> policyReadout,
        IReadOnlyDictionary<string, string> rejectedSideByRowId,
        IReadOnlyList<double> stepRewardMargins,
        IReadOnlyList<double>? stepPairImprovementRates = null)
    {
        // The summary refuses to work on incomparable captures: otherwise the rows
        // would be mixed up silently and the report would again become unreliable.
        if (referenceReadout.Count != policyReadout.Count)
            throw new InvalidOperationException("P0201_SEPARATION_PANEL_SIZE_DIFFERS");
        // The receipt shares must correspond to the same steps: otherwise the mean would be computed over a foreign set.
        if (stepPairImprovementRates is not null && stepPairImprovementRates.Count != stepRewardMargins.Count)
            throw new InvalidOperationException("P0201_SEPARATION_STEP_RECEIPT_COUNT_DIFFERS");

        // The reference capture is put into a dictionary by the row name, so as to match by name and not by order.
        var referenceByRowId = referenceReadout.ToDictionary(row => row.RowId, StringComparer.Ordinal);
        // The per-row indicators are assembled in the same order in which the policy panel was captured.
        var rows = new List<RowSeparation>(policyReadout.Count);
        foreach (var policyRow in policyReadout)
        {
            // The reference row must exist: otherwise there is nothing to compare with.
            if (!referenceByRowId.TryGetValue(policyRow.RowId, out var referenceRow))
                throw new InvalidOperationException("P0201_SEPARATION_ROW_MISSING_IN_REFERENCE:" + policyRow.RowId);
            // The right answer of both captures must match: different gold would mean a different panel.
            if (!string.Equals(referenceRow.Gold, policyRow.Gold, StringComparison.Ordinal))
                throw new InvalidOperationException("P0201_SEPARATION_GOLD_DIFFERS:" + policyRow.RowId);

            // The preferred side of a row is its right answer.
            var chosenSide = policyRow.Gold;
            // The rejected side is taken from the description of the pairs; for rows without a pair it is the opposite sign.
            var pairRow = rejectedSideByRowId.TryGetValue(policyRow.RowId, out var declaredRejected);
            var rejectedSide = pairRow ? declaredRejected! : OppositeSide(chosenSide);
            // A declared rejected side cannot match the preferred one.
            if (string.Equals(chosenSide, rejectedSide, StringComparison.Ordinal))
                throw new InvalidOperationException("P0201_SEPARATION_PAIR_SIDES_EQUAL:" + policyRow.RowId);

            // The difference of the sides in the reference: how much the reference already preferred the right sign.
            var referenceDifference = LogProbabilityOf(referenceRow, chosenSide) - LogProbabilityOf(referenceRow, rejectedSide);
            // The same difference in the trained policy.
            var policyDifference = LogProbabilityOf(policyRow, chosenSide) - LogProbabilityOf(policyRow, rejectedSide);
            // The shift relative to the reference: it is its sign that matches the sign of the reward margin.
            var relativeShift = policyDifference - referenceDifference;

            rows.Add(new RowSeparation
            {
                RowId = policyRow.RowId, // The row name is carried over as it is.
                PreferencePairRow = pairRow, // The mark that the row really was a training pair.
                ChosenSide = chosenSide, // The preferred side.
                RejectedSide = rejectedSide, // The rejected side.
                ReferenceLogProbabilityDifference = referenceDifference, // The difference of the sides in the reference.
                PolicyLogProbabilityDifference = policyDifference, // The difference of the sides in the policy.
                RelativeShiftVersusReference = relativeShift, // The shift of the policy relative to the reference.
                PanelPairReferenceRelativeImprovement = relativeShift > 0d, // The indicator at the level of a panel pair: whether it became better than in the reference.
                PolicyPreferenceWin = policyDifference > 0d, // The indicator of choosing the right side.
                GeneratedAnswerCorrect = string.Equals(policyRow.Produced, policyRow.Gold, StringComparison.Ordinal), // The indicator of a right answer.
                ProducedAnswer = policyRow.Produced, // What the model output.
                GoldAnswer = policyRow.Gold // What was right.
            });
        }

        // The panel shares are computed only over the real training pairs.
        var pairRows = rows.Where(row => row.PreferencePairRow).ToArray();

        return new ArmPreferenceSeparation
        {
            // The share of the arm's STEPS with a positive mean weighted reward margin.
            StepPositiveMeanRewardMarginRate = Rate(
                stepRewardMargins.Count(margin => margin > 0d), // The numerator: the steps with a positive mean weighted margin.
                stepRewardMargins.Count, // The denominator: all the step receipts of this arm.
                StepPositiveMeanRewardMarginMeaning), // The passport of the quantity in full.
            // The mean of the receipt shares: computed only over the passed shares of pairs, otherwise it stays unknown.
            MeanOfStepPairImprovementRates = MeanOfRates(stepPairImprovementRates),
            // The share of the training pairs of the final panel that moved relative to the reference.
            PanelPairReferenceRelativeImprovementRate = Rate(
                pairRows.Count(row => row.PanelPairReferenceRelativeImprovement), // The numerator: the pairs that moved in the needed direction.
                pairRows.Length, // The denominator: all the declared training pairs of the panel.
                PanelPairImprovementMeaning), // The passport of the quantity in full.
            // The share of choosing the right side of a pair by the policy itself.
            PolicyPreferenceWinRate = Rate(
                pairRows.Count(row => row.PolicyPreferenceWin), // The numerator: the pairs with a won side.
                pairRows.Length, // The denominator: all the declared training pairs of the panel.
                PolicyPreferenceWinMeaning), // The passport of the quantity in full.
            // The actual right answers of the ordinary consumer, laid out by the parts of the panel.
            GeneratedAnswerCorrectness = new GeneratedCorrectnessReading
            {
                TrainingRows = Count(rows, policyReadout, trainingRowsOnly: true), // The training part of the panel.
                ExamRows = Count(rows, policyReadout, trainingRowsOnly: false), // The held-out part of the panel.
                AllRows = Count(rows, policyReadout, trainingRowsOnly: null), // The whole panel.
                Meaning = GeneratedCorrectnessMeaning // The passport of the quantity in full.
            },
            Rows = rows, // The per-row indicators stay next to the shares.
            RewardMarginNote = RewardMarginNoteText, // A direct warning about the meaning of the reward margin.
            DifferentDenominatorsNote = DifferentDenominatorsWarningText // A direct warning about the different denominators.
        };
    }

    /// <summary>
    /// An explanatory note: how the share of this step's PAIRS and the mean weighted margin of the step are
    /// obtained from the margins of the step's pairs and their original weights. The note explains the semantics
    /// of the receipt already written and serves as the oracle of the check; the active computation
    /// is performed by the preference trainer, here there is neither a model pass nor a gradient.
    /// </summary>
    internal static StepAggregationExample DescribeStepAggregation(
        IReadOnlyList<double> pairMargins,
        IReadOnlyList<double> rawPairWeights)
    {
        // Without pairs there is nothing to compute: an empty step is not described by this note.
        if (pairMargins.Count == 0)
            throw new InvalidOperationException("P0201_STEP_AGGREGATION_NO_PAIRS");
        // Each margin must have its own original weight.
        if (pairMargins.Count != rawPairWeights.Count)
            throw new InvalidOperationException("P0201_STEP_AGGREGATION_WEIGHT_COUNT_DIFFERS");

        // Each weight is first raised to the lower cut-off: a zero weight becomes 0.01.
        var flooredWeights = rawPairWeights.Select(weight => Math.Max(VectorPathPairWeightFloor, weight)).ToArray();
        // The sum of the weights limited from below is the denominator of the normalisation.
        var totalWeight = flooredWeights.Sum();
        // The normalised weights: it is they that enter both the share of pairs and the mean margin of the step.
        var normalisedWeights = flooredWeights.Select(weight => weight / totalWeight).ToArray();
        // The share of the step's PAIRS: a weighted count of the pairs with a positive margin.
        var pairImprovementRate = normalisedWeights
            .Select((weight, index) => pairMargins[index] > 0d ? weight : 0d)
            .Sum();
        // The mean weighted margin of the step: it is its sign that decides whether the step is counted.
        var meanWeightedMargin = normalisedWeights
            .Select((weight, index) => weight * pairMargins[index])
            .Sum();

        return new StepAggregationExample
        {
            PairMargins = pairMargins.ToArray(), // The original pair margins.
            RawPairWeights = rawPairWeights.ToArray(), // The original pair weights before the processing.
            FlooredNormalisedWeights = normalisedWeights, // The weights after the lower cut-off and the normalisation.
            StepPairImprovementRate = pairImprovementRate, // The quantity of one step receipt.
            StepMeanWeightedRewardMargin = meanWeightedMargin, // The mean weighted margin of the step.
            StepCountsAsPositive = meanWeightedMargin > 0d // The indicator by which the step enters the share of steps.
        };
    }

    /// <summary>
    /// The relative gain in percent is given only with a defined base.
    /// A zero base and a change of the base's sign are not converted into a percentage: instead of an invented
    /// number the original values and the absolute difference stay.
    /// </summary>
    internal static RelativeGainReading DescribeRelativeGain(double baseValue, double comparedValue, string comparedQuantity)
    {
        // The absolute difference is defined with any base and is always kept.
        var absoluteDifference = comparedValue - baseValue;
        // A zero base: the percentage of improvement is undefined, we show the transition and the difference.
        if (baseValue == 0d)
            return new RelativeGainReading
            {
                ComparedQuantity = comparedQuantity, // What was compared.
                BaseValue = baseValue, // The base of the comparison.
                ComparedValue = comparedValue, // The compared value.
                AbsoluteDifference = absoluteDifference, // The absolute difference.
                RelativeGainDefined = false, // The percentage is undefined.
                RelativeGainPercent = null, // There is no invented number here.
                Reason = "база равна нулю: относительная величина не определена, показан переход 0 → значение и абсолютный прирост"
            };
        // Different signs of the base and the compared value: the percentage of improvement loses its meaning.
        if (Math.Sign(baseValue) != Math.Sign(comparedValue) && comparedValue != 0d)
            return new RelativeGainReading
            {
                ComparedQuantity = comparedQuantity, // What was compared.
                BaseValue = baseValue, // The base of the comparison.
                ComparedValue = comparedValue, // The compared value.
                AbsoluteDifference = absoluteDifference, // The absolute difference.
                RelativeGainDefined = false, // The percentage is undefined.
                RelativeGainPercent = null, // There is no invented number here.
                Reason = "знак показателя меняется: процент улучшения знаковой величины не определён, сравниваются исходные значения"
            };
        // The base is defined and the sign is kept: the percentage is computed from the absolute value of the base.
        return new RelativeGainReading
        {
            ComparedQuantity = comparedQuantity, // What was compared.
            BaseValue = baseValue, // The base of the comparison.
            ComparedValue = comparedValue, // The compared value.
            AbsoluteDifference = absoluteDifference, // The absolute difference.
            RelativeGainDefined = true, // The percentage is defined.
            RelativeGainPercent = absoluteDifference / Math.Abs(baseValue) * 100d, // The gain in percent of the absolute value of the base.
            Reason = "база отлична от нуля и знак сохраняется: прирост выражен в процентах от модуля базы"
        };
    }

    /// <summary>A share with an open numerator, an open denominator and a passport; an empty denominator does not turn into zero.</summary>
    private static RateReading Rate(int numerator, int denominator, MetricMeaning meaning) => new()
    {
        Value = denominator == 0 ? null : (double)numerator / denominator, // An empty denominator leaves the value unknown.
        Numerator = numerator, // The numerator is visible to the reader.
        Denominator = denominator, // The denominator is visible to the reader.
        Meaning = meaning // The passport of the quantity: the unit of observation, the weights, the aggregator, the phase, the sources.
    };

    /// <summary>
    /// The mean of receipt shares already computed. In the absence of receipts the value
    /// stays unknown with a human-readable reason: restoring it from the mean
    /// reward margin is forbidden, that is a different quantity.
    /// </summary>
    private static MeanOfRatesReading MeanOfRates(IReadOnlyList<double>? stepPairImprovementRates)
    {
        // There are no receipts: an honest unknown instead of a substituted number.
        if (stepPairImprovementRates is null || stepPairImprovementRates.Count == 0)
            return new MeanOfRatesReading
            {
                Value = null, // There is no value.
                ValueKnown = false, // A direct mark that it is unknown.
                UnknownReason = "неизвестно: доли пар по квитанциям шагов не переданы построителю; восстанавливать это среднее из среднего запаса вознаграждения запрещено, потому что это другая величина",
                SumOfStepRates = null, // There is no sum either.
                StepReceiptCount = 0, // Zero receipts.
                Meaning = MeanOfStepPairImprovementRatesMeaning // The passport of the quantity stays in place.
            };

        // The sum of the receipt shares: this is a sum of fractions and not a count of events.
        var sum = stepPairImprovementRates.Sum();
        return new MeanOfRatesReading
        {
            Value = sum / stepPairImprovementRates.Count, // The mean of the receipt shares.
            ValueKnown = true, // The value is computed from the passed receipts.
            UnknownReason = null, // There is no reason for an unknown value.
            SumOfStepRates = sum, // The sum of the shares is visible to the reader.
            StepReceiptCount = stepPairImprovementRates.Count, // How many receipts took part.
            Meaning = MeanOfStepPairImprovementRatesMeaning // The passport of the quantity.
        };
    }

    /// <summary>The count of right answers over the chosen part of the panel together with a list of the rows.</summary>
    private static CountReading Count(
        IReadOnlyList<RowSeparation> rows,
        IReadOnlyList<PanelObservation> policyReadout,
        bool? trainingRowsOnly)
    {
        // The flag of a training row is taken from the panel capture itself.
        var trainingByRowId = policyReadout.ToDictionary(row => row.RowId, row => row.TrainingRow, StringComparer.Ordinal);
        // The needed part of the panel is selected: the training one, the exam one or the whole panel.
        var selected = rows.Where(row => trainingRowsOnly is null || trainingByRowId[row.RowId] == trainingRowsOnly).ToArray();
        return new CountReading
        {
            Correct = selected.Count(row => row.GeneratedAnswerCorrect), // How many answers are right.
            Total = selected.Length, // How many rows are in this part.
            CorrectRowIds = selected.Where(row => row.GeneratedAnswerCorrect).Select(row => row.RowId).ToArray(), // The list of right rows.
            IncorrectRowIds = selected.Where(row => !row.GeneratedAnswerCorrect).Select(row => row.RowId).ToArray() // The list of wrong rows.
        };
    }

    /// <summary>The log-probability of the named side in this observation of the panel.</summary>
    private static double LogProbabilityOf(PanelObservation observation, string side) => side switch
    {
        "+" => observation.LogProbabilityOfPlus, // The "plus" side.
        "-" => observation.LogProbabilityOfMinus, // The "minus" side.
        _ => throw new InvalidOperationException("P0201_SEPARATION_UNKNOWN_SIDE:" + side) // This experiment does not describe other answers.
    };

    /// <summary>The opposite sign for a row that has no declared pair.</summary>
    private static string OppositeSide(string side) => side switch
    {
        "+" => "-", // The opposite of plus is minus.
        "-" => "+", // The opposite of minus is plus.
        _ => throw new InvalidOperationException("P0201_SEPARATION_UNKNOWN_SIDE:" + side) // This experiment does not describe other answers.
    };
}
