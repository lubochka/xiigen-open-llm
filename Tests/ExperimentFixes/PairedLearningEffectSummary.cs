// A pure helper for breaking down the ALREADY RECORDED readings of two training arms.
//
// Why it is needed, in human terms. Three completed experiments left lesson curves
// on disk: at each lesson it is recorded how many answer tokens are correct in each row
// of the panel and what margin the row has. The question that this helper answers is
// "how do the two arms differ on one and the same span of lessons". It must be answered
// by the paired difference at the matched points and not by comparing the range of each
// arm with one final figure.
//
// What is NOT here and cannot be. Neither a model factory, nor a trainer, nor a splitter
// of text into tokens, nor a schedule controller, nor a single access to the weights. Not
// one forward or backward pass, not one optimizer update. Only
// reading the saved JSON and arithmetic. Between calls the helper stores nothing:
// all the actions are static and pure, there are no mutable shared fields.
//
// What it does NOT prove, I say myself. It does not prove the stability of the difference over
// time, does not give a confidence interval, does not count the number of independent experiments
// and does not assign a single threshold of admission into the product. A repeated count of the saved
// numbers proves only the repeatability of the count and not the benefit of the training.
//
// The main rule of the conclusion: separate counters of the signs, a separate scope of the conclusion and
// a separate price. This helper deliberately does not give out a common flag "fit/unfit":
// the paired comparison card forbids such a common flag.
//
// Where this is recorded: the card "Compare a training result by the paired difference and
// by correctly named factors" (the file 63-paired-learning-effect-and-factor-contrasts.md),
// section 3 "Where to transfer the code", the line about this file; section 4 "The exact computation
// and the mathematical basis"; section 5 "The right matrix of 143" and section 6
// "The saved sources and future checks". The card about "the transfer of the repair after
// a collision of lessons" (the file 59-collision-repair-transfer.md) assigns this file
// in line 104.

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Security.Cryptography;
using System.Text.Json;

/// <summary>
/// One recorded reading of ONE panel row at ONE lesson of one arm.
/// This is the unit of the paired comparison: the panel value of a lesson is assembled from such
/// readings by averaging over the rows, and not the other way round.
/// </summary>
/// <param name="ExperimentId">The experiment to which the reading belongs.</param>
/// <param name="RunId">The run of the experiment: one and the same experiment may have been recorded more than once.</param>
/// <param name="ArmName">The arm: which treatment exactly is recorded in this file.</param>
/// <param name="Lesson">The number of the lesson in the training stream of this arm.</param>
/// <param name="Phase">The shared phase of the experiment, declared in advance, within which the points are comparable.</param>
/// <param name="PairId">The identification of the panel row, taken from the fixed list of names.</param>
/// <param name="Correct">How many answer tokens of this row are correct after this lesson.</param>
/// <param name="Denominator">Of how many tokens the answer of this row consists.</param>
/// <param name="Margin">The preference margin of the right answer of this row over the wrong one.</param>
/// <param name="ReadoutProfile">The reading profile: readings of different profiles are not spliced.</param>
/// <param name="TargetMapIdentity">The identification of the target map: when it changes, splicing is forbidden.</param>
/// <param name="TreatmentLabel">The label of the presented lesson. This is a description and NOT a key of mandatory equality.</param>
internal sealed record LearningReadoutPoint(
    string ExperimentId,
    string RunId,
    string ArmName,
    int Lesson,
    string Phase,
    string PairId,
    int Correct,
    int Denominator,
    double Margin,
    string ReadoutProfile,
    string TargetMapIdentity,
    string TreatmentLabel);

/// <summary>
/// A reading of the SOURCE row of the experiment at one lesson. The card requires it to be kept
/// separate from the panel: the fields of the source row describe one trained task and not
/// the whole panel, and mixing them into the panel fraction is forbidden.
/// </summary>
/// <param name="Lesson">The number of the lesson.</param>
/// <param name="TreatmentLabel">The label of the text presented at this lesson.</param>
/// <param name="SourceRowCorrect">Correct tokens of the source row after this lesson.</param>
/// <param name="SourceRowDenominator">The denominator of the source row.</param>
/// <param name="SourceRowMargin">The margin of the source row.</param>
internal sealed record PairedSourceRowReading(
    int Lesson,
    string TreatmentLabel,
    int SourceRowCorrect,
    int SourceRowDenominator,
    double SourceRowMargin);

/// <summary>
/// The declaration of one saved source: where it lies and under which identifications
/// to read it. The names of the panel rows and their denominators are declared HERE and not
/// invented from the position of a record in the file; on a mismatch with the file the helper
/// refuses and does not silently re-sort.
/// </summary>
/// <param name="ExperimentId">The experiment of the source.</param>
/// <param name="RunId">The run of the source.</param>
/// <param name="ArmName">The arm of the source.</param>
/// <param name="RelativePath">The path of the file relative to the repository root.</param>
/// <param name="Phase">The declared shared phase of the experiment.</param>
/// <param name="ReadoutProfile">The declared reading profile.</param>
/// <param name="TargetMapIdentity">The declared identification of the target map.</param>
/// <param name="OrderedPanel">The fixed list of the names of the panel rows IN READING ORDER.</param>
/// <param name="OrderedDenominators">The fixed denominators of the same rows in the same order.</param>
internal sealed record PairedArmSource(
    string ExperimentId,
    string RunId,
    string ArmName,
    string RelativePath,
    string Phase,
    string ReadoutProfile,
    string TargetMapIdentity,
    IReadOnlyList<string> OrderedPanel,
    IReadOnlyList<int> OrderedDenominators);

/// <summary>
/// A read arm in full: the fingerprint of the file, all the panel readings, the readings
/// of the source row and the lists of the noticed violations of order and of identifications. The violations
/// are returned to the outside and not corrected inside.
/// </summary>
/// <param name="Source">The declaration of the source by which the reading was done.</param>
/// <param name="AbsolutePath">The full path by which the file was actually opened.</param>
/// <param name="FileBytes">The size of the file in bytes.</param>
/// <param name="FileSha256">The fingerprint of the file content in hexadecimal form.</param>
/// <param name="RecordCount">How many lesson records there are in the file.</param>
/// <param name="OutOfOrderLessons">The lessons that violated the ascending order of numbers in the file.</param>
/// <param name="DuplicateLessons">The lessons that occurred in the file more than once.</param>
/// <param name="PanelIdentityMismatchLessons">The lessons where the denominators of the panel diverge from the declared ones.</param>
/// <param name="PanelPoints">All the panel readings: lesson × panel row.</param>
/// <param name="SourceRowReadings">The readings of the source row by lessons.</param>
internal sealed record PairedArmReadout(
    PairedArmSource Source,
    string AbsolutePath,
    long FileBytes,
    string FileSha256,
    int RecordCount,
    IReadOnlyList<int> OutOfOrderLessons,
    IReadOnlyList<int> DuplicateLessons,
    IReadOnlyList<int> PanelIdentityMismatchLessons,
    IReadOnlyList<LearningReadoutPoint> PanelPoints,
    IReadOnlyList<PairedSourceRowReading> SourceRowReadings);

/// <summary>
/// The specification of a comparison: what with what, on which span of lessons and by which panel. All this
/// is declared BEFORE the value of the difference is read, otherwise the window and the panel could be
/// fitted to the desired result.
/// </summary>
/// <param name="ComparisonId">The human-readable name of the comparison for the run log.</param>
/// <param name="LeftArmName">The arm standing FIRST in the difference (the minuend).</param>
/// <param name="RightArmName">The arm that is SUBTRACTED.</param>
/// <param name="WindowFirstLesson">The first lesson of the window, inclusive.</param>
/// <param name="WindowLastLesson">The last lesson of the window, inclusive.</param>
/// <param name="OrderedPanel">The fixed list of the panel rows in reading order.</param>
/// <param name="OrderedDenominators">The fixed denominators of the same rows.</param>
/// <param name="Phase">The declared shared phase of the experiment.</param>
/// <param name="ReadoutProfile">The declared reading profile.</param>
/// <param name="TargetMapIdentity">The declared identification of the target map.</param>
/// <param name="PanelPairsPresentInTraining">The panel rows that were presented in the training of at least one arm.</param>
/// <param name="TrainingExposureEstablished">Whether the composition of what was presented in training is established at all for this source.</param>
internal sealed record EffectComparisonSpec(
    string ComparisonId,
    string LeftArmName,
    string RightArmName,
    int WindowFirstLesson,
    int WindowLastLesson,
    IReadOnlyList<string> OrderedPanel,
    IReadOnlyList<int> OrderedDenominators,
    string Phase,
    string ReadoutProfile,
    string TargetMapIdentity,
    IReadOnlyList<string> PanelPairsPresentInTraining,
    bool TrainingExposureEstablished)
{
    /// <summary>The full declared length of the window in lessons: both ends are included.</summary>
    internal int DeclaredWindowLength
        // The window 290…410 inclusive is 121 lessons and not 120.
        => WindowLastLesson - WindowFirstLesson + 1;

    /// <summary>
    /// Whether the status of the panel as an exam is established at all. An empty list of what was presented in
    /// training means NOTHING by itself: it may mean "nothing was
    /// presented", and it may mean "the composition of what was presented is unknown". These two
    /// cases are distinguished here, otherwise a lack of knowledge would silently turn into independence.
    /// </summary>
    internal bool PanelHoldoutStatusEstablished
        // While the composition of what was presented is not established, there is nothing to say about the status of the panel.
        => TrainingExposureEstablished;

    /// <summary>
    /// A set counts as an independent exam panel only when the composition
    /// of what was presented in training is ESTABLISHED and not a single panel row is part of it.
    /// The flag is DERIVED from the declared list and not recorded as a separate word: this way it
    /// cannot be claimed contrary to one's own data.
    /// </summary>
    internal bool PanelIsIndependentHoldout
        // An unestablished composition does not give independence.
        => TrainingExposureEstablished
            // Even one trained row in the panel, and the whole panel is no longer an exam.
            && PanelPairsPresentInTraining.Count == 0;
}

/// <summary>
/// One axis of the paired difference with ALL its counters. There is deliberately no common fitness
/// flag here: the card requires separate counters and not one flag.
/// </summary>
/// <param name="AxisName">The human-readable name of the axis for the run log.</param>
/// <param name="Mean">The mean value of the difference over the matched points.</param>
/// <param name="Minimum">The smallest difference among the matched points.</param>
/// <param name="Maximum">The largest difference among the matched points.</param>
/// <param name="Range">The range of the difference: the largest minus the smallest.</param>
/// <param name="PositiveCount">How many points gave a difference greater than zero.</param>
/// <param name="NegativeCount">How many points gave a difference less than zero.</param>
/// <param name="ZeroCount">How many points gave an even tie.</param>
/// <param name="MeanSign">The sign of the mean: 1, −1 or 0.</param>
/// <param name="MajoritySign">The most frequent NON-zero sign, or a tie between them.</param>
/// <param name="MajorityFraction">The share of the most frequent non-zero sign among ALL the matched points.</param>
/// <param name="MajorityAgreesWithMeanSign">Whether the most frequent sign matched the sign of the mean.</param>
internal sealed record PairedEffectAxis(
    string AxisName,
    double Mean,
    double Minimum,
    double Maximum,
    double Range,
    int PositiveCount,
    int NegativeCount,
    int ZeroCount,
    int MeanSign,
    string MajoritySign,
    double MajorityFraction,
    bool MajorityAgreesWithMeanSign);

/// <summary>
/// The outcome of the paired comparison of two arms. Both columns, the fraction of correct tokens and the margin,
/// are kept side by side; the card directly forbids choosing the convenient one of them.
/// </summary>
/// <param name="ComparisonId">The human-readable name of the comparison.</param>
/// <param name="RefusalCode">The identification of a refusal, or the absence of a refusal. This is an identification and not a verdict of benefit.</param>
/// <param name="Orientation">Which arm was subtracted from which, in human words.</param>
/// <param name="DeclaredWindowLength">The full declared length of the window.</param>
/// <param name="MatchedPoints">How many points of the window actually matched in both arms.</param>
/// <param name="MissingLessons">The lessons of the window that are absent from at least one arm.</param>
/// <param name="DuplicateLessons">The lessons of the window recorded more than once.</param>
/// <param name="RejectedLessons">The lessons of the window rejected because of an unusable denominator.</param>
/// <param name="TreatmentLabelDifferences">At how many matched lessons the treatment labels of the arms diverged.</param>
/// <param name="Fraction">The axis of the fraction of correct tokens.</param>
/// <param name="Margin">The axis of the preference margin.</param>
/// <param name="TrajectoryScope">Whether there is a trajectory at all, or it is not measured.</param>
/// <param name="PanelHoldoutStatusEstablished">Whether the status of the panel as an exam is established at all.</param>
/// <param name="PanelIsIndependentHoldout">Whether the panel is an independent exam; with an unestablished status it is not.</param>
/// <param name="Scope">The scope of the conclusion in human words.</param>
/// <param name="CostNote">The price of this count in calls to the model.</param>
internal sealed record PairedEffectSummary(
    string ComparisonId,
    string RefusalCode,
    string Orientation,
    int DeclaredWindowLength,
    int MatchedPoints,
    IReadOnlyList<int> MissingLessons,
    IReadOnlyList<int> DuplicateLessons,
    IReadOnlyList<int> RejectedLessons,
    int TreatmentLabelDifferences,
    PairedEffectAxis? Fraction,
    PairedEffectAxis? Margin,
    string TrajectoryScope,
    bool PanelHoldoutStatusEstablished,
    bool PanelIsIndependentHoldout,
    string Scope,
    string CostNote);

/// <summary>
/// A semantic CELL of the factor breakdown: the intersection of the name factor and the rule
/// factor. A cell is not arm A and not arm B: inside a cell the difference
/// "the arm that taught the sign" minus "the arm that taught the absolute value" is already computed, and the names of the arms
/// are stored separately so that they cannot be confused with the letters of the cells.
/// </summary>
/// <param name="CellName">The letter of the cell by the table of the card.</param>
/// <param name="NamePresenceLabel">The name factor: whether the name of the row contains the sign word.</param>
/// <param name="RuleLabel">The rule factor: which rule the row asks for.</param>
/// <param name="PairIds">The panel rows that got into this cell.</param>
/// <param name="SignTrainedArmName">The arm that taught the correct sign.</param>
/// <param name="AbsTrainedArmName">The arm that taught the absolute value.</param>
/// <param name="MacroLessons">The lessons at which the cell is computed.</param>
/// <param name="FractionEffectByStep">The difference of the fraction of correct tokens by steps.</param>
/// <param name="MarginEffectByStep">The difference of the margin by steps.</param>
/// <param name="PairCheckpoints">The number of pair readings: the rows of the cell multiplied by the steps.</param>
internal sealed record NamedCellEffect(
    string CellName,
    string NamePresenceLabel,
    string RuleLabel,
    IReadOnlyList<string> PairIds,
    string SignTrainedArmName,
    string AbsTrainedArmName,
    IReadOnlyList<int> MacroLessons,
    IReadOnlyList<double> FractionEffectByStep,
    IReadOnlyList<double> MarginEffectByStep,
    int PairCheckpoints);

/// <summary>A request for one contrast: which cell is subtracted from which.</summary>
/// <param name="MinuendCell">The minuend cell.</param>
/// <param name="SubtrahendCell">The subtrahend cell.</param>
internal sealed record FactorContrastRequest(string MinuendCell, string SubtrahendCell);

/// <summary>
/// The specification of the factor breakdown: the window, the declared number of macro steps, the number of rows in
/// a cell and the list of the requested contrasts.
/// </summary>
/// <param name="ExperimentId">The experiment from which the matrix is built.</param>
/// <param name="SignTrainedArmName">The arm that taught the correct sign.</param>
/// <param name="AbsTrainedArmName">The arm that taught the absolute value.</param>
/// <param name="WindowFirstLesson">The first lesson of the window, inclusive.</param>
/// <param name="WindowLastLesson">The last lesson of the window, inclusive.</param>
/// <param name="DeclaredMacroSteps">The declared number of macro steps of the window.</param>
/// <param name="DeclaredPairsPerCell">The declared number of panel rows in one cell.</param>
/// <param name="Contrasts">The requested contrasts.</param>
internal sealed record FactorContrastSpec(
    string ExperimentId,
    string SignTrainedArmName,
    string AbsTrainedArmName,
    int WindowFirstLesson,
    int WindowLastLesson,
    int DeclaredMacroSteps,
    int DeclaredPairsPerCell,
    IReadOnlyList<FactorContrastRequest> Contrasts);

/// <summary>
/// The label of a contrast, DERIVED from the coordinates of the cells. It is here that the historical
/// error of the name is corrected: the label is not accepted as input in words but is
/// computed from which factor the two cells share and which one differs.
/// </summary>
/// <param name="MinuendCell">The minuend cell.</param>
/// <param name="SubtrahendCell">The subtrahend cell.</param>
/// <param name="VariedFactorName">The factor that CHANGES between the cells: it is its contribution that is measured.</param>
/// <param name="HeldFactorName">The factor that the cells SHARE.</param>
/// <param name="HeldFactorValue">The value of the shared factor.</param>
/// <param name="IsSingleFactorContrast">Whether it is true that exactly one factor differs.</param>
/// <param name="DerivedLabel">The whole human-readable label of the contrast.</param>
internal sealed record FactorContrastNaming(
    string MinuendCell,
    string SubtrahendCell,
    string VariedFactorName,
    string HeldFactorName,
    string HeldFactorValue,
    bool IsSingleFactorContrast,
    string DerivedLabel);

/// <summary>One computed contrast: the label by coordinates and both axes side by side.</summary>
/// <param name="Naming">The label derived from the coordinates of the cells.</param>
/// <param name="Fraction">The axis of the fraction of correct tokens.</param>
/// <param name="Margin">The axis of the preference margin.</param>
internal sealed record FactorContrastResult(
    FactorContrastNaming Naming,
    PairedEffectAxis Fraction,
    PairedEffectAxis Margin);

/// <summary>The mean of one cell on both axes and its own denominators.</summary>
/// <param name="CellName">The letter of the cell.</param>
/// <param name="NamePresenceLabel">The name factor.</param>
/// <param name="RuleLabel">The rule factor.</param>
/// <param name="MacroSteps">How many macro steps are computed.</param>
/// <param name="PairCheckpoints">How many pair readings stand behind these steps.</param>
/// <param name="Fraction">The axis of the fraction of correct tokens.</param>
/// <param name="Margin">The axis of the preference margin.</param>
internal sealed record FactorCellMean(
    string CellName,
    string NamePresenceLabel,
    string RuleLabel,
    int MacroSteps,
    int PairCheckpoints,
    PairedEffectAxis Fraction,
    PairedEffectAxis Margin);

/// <summary>
/// The outcome of the factor breakdown: the means of the cells, the contrasts labelled by coordinates,
/// the scope of the conclusion and the price. There is no common flag "who won, the name or the rule" here:
/// the two axes give a different order of the cells, and the card forbids reducing them to one conclusion.
/// </summary>
/// <param name="ExperimentId">The experiment from which the matrix is built.</param>
/// <param name="RefusalCode">The identification of a refusal, or the absence of a refusal.</param>
/// <param name="DeclaredMacroSteps">The declared number of macro steps.</param>
/// <param name="MacroSteps">The actual number of macro steps.</param>
/// <param name="Cells">The means of the cells.</param>
/// <param name="Contrasts">The computed contrasts with the derived labels.</param>
/// <param name="Scope">The scope of the conclusion in human words.</param>
/// <param name="CostNote">The price of this count in calls to the model.</param>
internal sealed record FactorContrastSummary(
    string ExperimentId,
    string RefusalCode,
    int DeclaredMacroSteps,
    int MacroSteps,
    IReadOnlyList<FactorCellMean> Cells,
    IReadOnlyList<FactorContrastResult> Contrasts,
    string Scope,
    string CostNote);

/// <summary>
/// A pure breakdown of already recorded readings: reading the saved curves, the paired difference
/// at the matched points and the factor breakdown by the semantic coordinates of the cells.
/// Not a single call to a model, a trainer or weights; there is no state between calls.
/// </summary>
internal static class PairedLearningEffectSummary
{
    /// <summary>
    /// The tolerance of recounting numbers derived from raw records: one billionth
    /// in absolute value. This is a tolerance of the REPEATED COMPUTATION of saved
    /// numbers and NOT a threshold of benefit and not a permitted amount of deterioration. The integer counters and
    /// the identifications are compared exactly, without any tolerance.
    /// </summary>
    internal const double RawDerivedAbsoluteTolerance = 1e-9d;

    /// <summary>The identification "there was no refusal".</summary>
    internal const string NoRefusal = "NONE";

    /// <summary>The arms are not called by the names that are declared in the comparison specification.</summary>
    internal const string ArmNameMismatchRefusal = "PAIRED_EFFECT_ARM_NAME_MISMATCH";

    /// <summary>The reading profiles of the arms differ: splicing is forbidden.</summary>
    internal const string ReadoutProfileMismatchRefusal = "PAIRED_EFFECT_READOUT_PROFILE_MISMATCH";

    /// <summary>The target map identifications of the arms differ: splicing is forbidden.</summary>
    internal const string TargetMapMismatchRefusal = "PAIRED_EFFECT_TARGET_MAP_MISMATCH";

    /// <summary>The declared shared phase of the experiment did not match the readings.</summary>
    internal const string PhaseMismatchRefusal = "PAIRED_EFFECT_PHASE_MISMATCH";

    /// <summary>The composition or the order of the panel rows did not match the fixed list.</summary>
    internal const string PanelIdentityMismatchRefusal = "PAIRED_EFFECT_PANEL_IDENTITY_MISMATCH";

    /// <summary>A cell with the requested name is absent from the factor breakdown.</summary>
    internal const string UnknownCellRefusal = "FACTOR_CONTRAST_UNKNOWN_CELL";

    /// <summary>The step series of the cells have different lengths: they must not be subtracted point by point.</summary>
    internal const string CellLengthMismatchRefusal = "FACTOR_CONTRAST_CELL_LENGTH_MISMATCH";

    /// <summary>
    /// The identification of the observation did not match between the cells: either the lesson numbers diverged, or
    /// the number of values of an axis does not equal the number of lessons of its cell. In both cases
    /// a pointwise difference would join DIFFERENT lessons, so the numbers are not given out at all.
    /// </summary>
    internal const string CellLessonIdentityMismatchRefusal =
        "FACTOR_CONTRAST_CELL_LESSON_IDENTITY_MISMATCH";

    /// <summary>There is a trajectory: there are enough matched points for a series.</summary>
    internal const string TrajectoryMeasuredScope = "trajectory_measured";

    /// <summary>There is no trajectory: no series came out, the final readings are kept as they are.</summary>
    internal const string TrajectoryNotMeasuredScope = "trajectory_not_measured";

    /// <summary>The most frequent sign is positive.</summary>
    internal const string PositiveMajority = "positive";

    /// <summary>The most frequent sign is negative.</summary>
    internal const string NegativeMajority = "negative";

    /// <summary>There are exactly as many positive points as negative ones: no direction is chosen.</summary>
    internal const string TieMajority = "tie";

    /// <summary>The name factor of a row: the name contains the sign word.</summary>
    internal const string NameContainsSign = "имя содержит слово знака";

    /// <summary>The name factor of a row: the name does not contain the sign word.</summary>
    internal const string NameWithoutSign = "имя без слова знака";

    /// <summary>The rule factor: the row asks to return the sign.</summary>
    internal const string RuleSign = "правило знака";

    /// <summary>The rule factor: the row asks to double the value.</summary>
    internal const string RuleDoubling = "правило удвоения";

    /// <summary>The name factor changes: the contribution of the name is measured.</summary>
    internal const string VariedFactorName = "имя";

    /// <summary>The rule factor changes: the contribution of the rule is measured.</summary>
    internal const string VariedFactorRule = "правило";

    /// <summary>Both factors change at once: there is no single-factor contribution here.</summary>
    internal const string VariedFactorBoth = "оба признака";

    /// <summary>Not a single factor changes: the contrast is undefined.</summary>
    internal const string VariedFactorNone = "ни один признак";

    /// <summary>
    /// The price of this breakdown in calls to the model. It is zero by the model and NOT zero
    /// by time: the breakdown of six files reads the disk and does arithmetic.
    /// </summary>
    internal const string ZeroModelCostNote =
        "0 прямых проходов, 0 обратных, 0 обновлений оптимизатора, 0 загрузок весов, "
        + "модель не создаётся вовсе; расход диска и времени на разбор JSON не нулевой";

    /// <summary>
    /// The scope of the conclusion of the paired comparison, written out in human words. It
    /// says exactly what the comparison proves and directly denies what it does not
    /// prove.
    /// </summary>
    internal const string PairedComparisonScope =
        "повторный счёт сохранённой парной разницы на объявленном окне одной панели; "
        + "это не доверительный интервал, не число независимых опытов и не порог допуска";

    /// <summary>
    /// The scope of the conclusion of the factor breakdown. It separately denies the conclusion "the model learns
    /// only the name" and the conclusion "the rule is always more important".
    /// </summary>
    internal const string FactorContrastScope =
        "контрасты одной закреплённой панели по двум осям раздельно; "
        + "победитель между именем и правилом не установлен и в один вывод не сводится";

    /// <summary>
    /// Climbs from the build directory of the tests to the repository root, recognising it by
    /// the solution file. Throwing on failure is intentional: an unreachable root is an error
    /// of the input evidence, and it must not be passed off as a successful breakdown.
    /// </summary>
    internal static string ResolveRepositoryRoot()
    {
        // The count begins from the directory from which the tests are launched.
        var current = new DirectoryInfo(AppContext.BaseDirectory);

        // The climb continues while there is somewhere to climb.
        while (current is not null)
        {
            // The repository root is identified by the solution file, not by the directory name.
            if (File.Exists(Path.Combine(current.FullName, "LlmFromScratch.sln")))
                return current.FullName;

            // A step one directory up.
            current = current.Parent;
        }

        // The root is not found: this is an input error and not the absence of a training effect.
        throw new DirectoryNotFoundException("PAIRED_LEARNING_EFFECT_REPOSITORY_ROOT_NOT_FOUND");
    }

    /// <summary>
    /// The fingerprint of the file content in hexadecimal form. It is needed to distinguish
    /// two independent confirmations from one and the same saved repeat.
    /// </summary>
    /// <param name="absolutePath">The full path of the file being read.</param>
    internal static string FileFingerprint(string absolutePath)
        // The fingerprint is computed over the bytes of the whole file, without parsing the content.
        => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(absolutePath))).ToLowerInvariant();

    /// <summary>
    /// Answers whether two saved sources are one and the same repeat. Two
    /// byte-for-byte equal files are ONE observation recorded twice and not two
    /// independent confirmations.
    /// </summary>
    /// <param name="firstAbsolutePath">The full path of the first file.</param>
    /// <param name="secondAbsolutePath">The full path of the second file.</param>
    internal static bool AreSavedReplaysOfTheSameArm(
        string firstAbsolutePath,
        string secondAbsolutePath)
        // The comparison goes by the fingerprints so as not to hold both files whole in memory.
        => string.Equals(
            FileFingerprint(firstAbsolutePath),
            FileFingerprint(secondAbsolutePath),
            StringComparison.Ordinal);

    /// <summary>
    /// Reads one arm from the saved lesson curve. The names of the panel rows are taken from
    /// the declaration of the source, and their match with the file is proven by the denominators:
    /// on a divergence the lesson gets into the list of mismatched identifications and is not
    /// re-sorted silently.
    /// </summary>
    /// <param name="repositoryRoot">The repository root.</param>
    /// <param name="source">The declaration of the source.</param>
    internal static PairedArmReadout LoadArm(string repositoryRoot, PairedArmSource source)
    {
        // The full path is built from the root and the declared relative path.
        var absolutePath = Path.Combine(
            repositoryRoot,
            source.RelativePath.Replace('/', Path.DirectorySeparatorChar));

        // An unreachable file is an error of the input evidence; looking for another source is forbidden.
        if (!File.Exists(absolutePath))
            throw new FileNotFoundException(
                "PAIRED_LEARNING_EFFECT_SAVED_SOURCE_UNREACHABLE: " + absolutePath,
                absolutePath);

        // The size of the file gets into the report: it is compared with the one declared in the card.
        var fileBytes = new FileInfo(absolutePath).Length;

        // The fingerprint of the content is computed before parsing: it identifies exactly these bytes.
        var fingerprint = FileFingerprint(absolutePath);

        // Parsing the saved array of lesson records.
        using var document = JsonDocument.Parse(File.ReadAllText(absolutePath));

        // The collected panel readings: lesson × panel row.
        var panelPoints = new List<LearningReadoutPoint>();

        // The collected readings of the source row of the experiment, separately from the panel.
        var sourceRowReadings = new List<PairedSourceRowReading>();

        // The lessons that violated the ascending order of numbers right in the file.
        var outOfOrder = new List<int>();

        // The lessons that occurred in the file more than once.
        var duplicates = new List<int>();

        // The lessons where the denominators of the panel diverge from the fixed list.
        var identityMismatch = new List<int>();

        // The lesson numbers already met: repeats are caught by them.
        var seenLessons = new HashSet<int>();

        // The number of the previous lesson: a violation of the order is caught by it.
        var previousLesson = int.MinValue;

        // The counter of the file records for the report.
        var recordCount = 0;

        // Walking all the records of the array in the order in which they lie in the file.
        foreach (var record in document.RootElement.EnumerateArray())
        {
            // The lesson number of this record.
            var lesson = record.GetProperty("lesson").GetInt32();

            // The record is counted in the total regardless of the further checks.
            recordCount++;

            // The order of the numbers is checked by the file and not restored by sorting.
            if (previousLesson != int.MinValue && lesson <= previousLesson)
                outOfOrder.Add(lesson);

            // The previous number is moved to the current one.
            previousLesson = lesson;

            // A repeat of a lesson number is recorded and not parsed further.
            if (!seenLessons.Add(lesson))
            {
                // A repeated record of the same lesson is a violation of identification and not data.
                duplicates.Add(lesson);
                continue;
            }

            // The label of the text presented at this lesson: this is a description, not a key.
            var treatmentLabel = record.GetProperty("text").GetString() ?? string.Empty;

            // The reading of the source row of the experiment: it is NOT a panel reading and is stored separately.
            sourceRowReadings.Add(new PairedSourceRowReading(
                lesson,
                treatmentLabel,
                record.GetProperty("chosenCorrectTokens").GetInt32(),
                record.GetProperty("denominator").GetInt32(),
                record.GetProperty("meanLogPMargin").GetDouble()));

            // The correct tokens of the panel rows in the order of the file record.
            var correct = ReadIntArray(record, "signFamilyCorrect");

            // The denominators of the panel rows in the order of the file record.
            var denominators = ReadIntArray(record, "signFamilyDenominator");

            // The margins of the panel rows in the order of the file record.
            var margins = ReadDoubleArray(record, "signFamilyMargins");

            // The identification of the panel: the lengths and the denominators must match the declared ones.
            if (correct.Count != source.OrderedPanel.Count
                || denominators.Count != source.OrderedPanel.Count
                || margins.Count != source.OrderedPanel.Count
                || !denominators.SequenceEqual(source.OrderedDenominators))
            {
                // A mismatch of identifications is recorded, and the lesson is not taken into the panel.
                identityMismatch.Add(lesson);
                continue;
            }

            // Each panel row gives one panel reading of this lesson.
            for (var index = 0; index < source.OrderedPanel.Count; index++)
            {
                // The name of the row is taken from the fixed list and not from the position in the JSON.
                panelPoints.Add(new LearningReadoutPoint(
                    source.ExperimentId,
                    source.RunId,
                    source.ArmName,
                    lesson,
                    source.Phase,
                    source.OrderedPanel[index],
                    correct[index],
                    denominators[index],
                    margins[index],
                    source.ReadoutProfile,
                    source.TargetMapIdentity,
                    treatmentLabel));
            }
        }

        // The arm is assembled in full together with all the noticed violations.
        return new PairedArmReadout(
            source,
            absolutePath,
            fileBytes,
            fingerprint,
            recordCount,
            outOfOrder,
            duplicates,
            identityMismatch,
            panelPoints,
            sourceRowReadings);
    }

    /// <summary>
    /// Computes the paired difference of two arms on the declared window. The order of assembly is strict:
    /// first the mean over the panel rows AT EACH point, only then the difference of the arms, and
    /// only after that the signs and the mean over time. A common score by the sum of tokens and the sum
    /// of denominators is forbidden: the lengths of the answers of the rows are different.
    /// </summary>
    /// <param name="left">The panel readings of the minuend arm.</param>
    /// <param name="right">The panel readings of the subtrahend arm.</param>
    /// <param name="spec">The comparison specification, declared before the values are read.</param>
    internal static PairedEffectSummary Summarize(
        IReadOnlyList<LearningReadoutPoint> left,
        IReadOnlyList<LearningReadoutPoint> right,
        EffectComparisonSpec spec)
    {
        // The human-readable record of the direction of the difference for the run log.
        var orientation = spec.LeftArmName + " минус " + spec.RightArmName;

        // The names of the arms must match the declared ones, otherwise the difference is turned the wrong way.
        if (left.Any(point => !string.Equals(point.ArmName, spec.LeftArmName, StringComparison.Ordinal))
            || right.Any(point => !string.Equals(point.ArmName, spec.RightArmName, StringComparison.Ordinal)))
            return Refusal(spec, orientation, ArmNameMismatchRefusal);

        // The reading profile must be one: different profiles are not comparable.
        if (left.Concat(right).Any(point =>
                !string.Equals(point.ReadoutProfile, spec.ReadoutProfile, StringComparison.Ordinal)))
            return Refusal(spec, orientation, ReadoutProfileMismatchRefusal);

        // The target map must be one: a change of it forbids splicing the readings.
        if (left.Concat(right).Any(point =>
                !string.Equals(point.TargetMapIdentity, spec.TargetMapIdentity, StringComparison.Ordinal)))
            return Refusal(spec, orientation, TargetMapMismatchRefusal);

        // The shared phase of the experiment must match the declared one.
        if (left.Concat(right).Any(point =>
                !string.Equals(point.Phase, spec.Phase, StringComparison.Ordinal)))
            return Refusal(spec, orientation, PhaseMismatchRefusal);

        // The readings of the arms are laid out by lessons to look for matched points.
        var leftByLesson = left.GroupBy(point => point.Lesson).ToDictionary(group => group.Key, group => group.ToList());
        var rightByLesson = right.GroupBy(point => point.Lesson).ToDictionary(group => group.Key, group => group.ToList());

        // The lessons of the window absent from at least one arm.
        var missing = new List<int>();

        // The lessons of the window recorded more than once in at least one arm.
        var duplicates = new List<int>();

        // The lessons of the window rejected because of an unusable denominator.
        var rejected = new List<int>();

        // The differences of the fraction of correct tokens at the matched points.
        var fractionDeltas = new List<double>();

        // The differences of the margin at the same points.
        var marginDeltas = new List<double>();

        // At how many matched lessons the treatment labels of the arms diverged.
        var labelDifferences = 0;

        // The window is walked by the declared lesson numbers, both ends included.
        for (var lesson = spec.WindowFirstLesson; lesson <= spec.WindowLastLesson; lesson++)
        {
            // A point is needed in both arms: a one-sided point gives no paired difference.
            if (!leftByLesson.TryGetValue(lesson, out var leftPoints)
                || !rightByLesson.TryGetValue(lesson, out var rightPoints))
            {
                // A gap is recorded to the outside: a point has no right to vanish silently.
                missing.Add(lesson);
                continue;
            }

            // An unusable denominator is checked FIRST: zero out of zero does not turn into
            // a zero fraction and is not passed off as a mismatch of the panel identifications.
            if (leftPoints.Any(point => point.Denominator <= 0)
                || rightPoints.Any(point => point.Denominator <= 0))
            {
                // The rejected lesson is visible from outside together with its number.
                rejected.Add(lesson);
                continue;
            }

            // The composition of the panel at the point must match the fixed list and its order.
            if (!MatchesDeclaredPanel(leftPoints, spec) || !MatchesDeclaredPanel(rightPoints, spec))
            {
                // A repeat of a row inside a lesson is visible as an extra record of the same name.
                if (leftPoints.Count != spec.OrderedPanel.Count
                    || rightPoints.Count != spec.OrderedPanel.Count)
                    duplicates.Add(lesson);
                else
                    return Refusal(spec, orientation, PanelIdentityMismatchRefusal);

                // Such a lesson is not taken into the count.
                continue;
            }

            // The mean of the fraction of correct tokens over the panel rows at this point, on the left.
            var leftFraction = leftPoints.Average(point => point.Correct / (double)point.Denominator);

            // The same on the right.
            var rightFraction = rightPoints.Average(point => point.Correct / (double)point.Denominator);

            // The mean of the margin over the panel rows at this point, on the left.
            var leftMargin = leftPoints.Average(point => point.Margin);

            // The same on the right.
            var rightMargin = rightPoints.Average(point => point.Margin);

            // The difference of the fraction of correct tokens in the declared direction.
            fractionDeltas.Add(leftFraction - rightFraction);

            // The difference of the margin in the same direction.
            marginDeltas.Add(leftMargin - rightMargin);

            // A divergence of labels is counted, but it does NOT throw out the point and does NOT equate the arms.
            if (!string.Equals(
                    leftPoints[0].TreatmentLabel,
                    rightPoints[0].TreatmentLabel,
                    StringComparison.Ordinal))
                labelDifferences++;
        }

        // There is a trajectory only when there are enough matched points for a series, that is, two or more.
        var trajectoryScope = fractionDeltas.Count >= 2
            ? TrajectoryMeasuredScope
            : TrajectoryNotMeasuredScope;

        // The outcome of the comparison: both columns side by side, the convenient one must not be chosen.
        return new PairedEffectSummary(
            spec.ComparisonId,
            NoRefusal,
            orientation,
            spec.DeclaredWindowLength,
            fractionDeltas.Count,
            missing,
            duplicates,
            rejected,
            labelDifferences,
            Axis("доля верных знаков", fractionDeltas),
            Axis("отступ предпочтения", marginDeltas),
            trajectoryScope,
            spec.PanelHoldoutStatusEstablished,
            spec.PanelIsIndependentHoldout,
            PairedComparisonScope,
            ZeroModelCostNote);
    }

    /// <summary>
    /// Assembles one semantic cell of the factor breakdown. The order is strict: at
    /// EACH step of the window the rows of the cell are first averaged in both arms, and only
    /// then is the difference "the one that taught the sign" minus "the one that taught the absolute value" taken.
    /// </summary>
    /// <param name="cellName">The letter of the cell by the table of the card.</param>
    /// <param name="namePresenceLabel">The name factor of the rows of the cell.</param>
    /// <param name="ruleLabel">The rule factor of the rows of the cell.</param>
    /// <param name="pairIds">The panel rows that got into the cell.</param>
    /// <param name="signTrainedArm">The panel readings of the arm that taught the sign.</param>
    /// <param name="absTrainedArm">The panel readings of the arm that taught the absolute value.</param>
    /// <param name="spec">The specification of the factor breakdown.</param>
    internal static NamedCellEffect BuildCell(
        string cellName,
        string namePresenceLabel,
        string ruleLabel,
        IReadOnlyList<string> pairIds,
        IReadOnlyList<LearningReadoutPoint> signTrainedArm,
        IReadOnlyList<LearningReadoutPoint> absTrainedArm,
        FactorContrastSpec spec)
    {
        // The readings of the arm that taught the sign, by lessons and only for the rows of this cell.
        var signByLesson = signTrainedArm
            .Where(point => pairIds.Contains(point.PairId))
            .GroupBy(point => point.Lesson)
            .ToDictionary(group => group.Key, group => group.ToList());

        // The same for the arm that taught the absolute value.
        var absByLesson = absTrainedArm
            .Where(point => pairIds.Contains(point.PairId))
            .GroupBy(point => point.Lesson)
            .ToDictionary(group => group.Key, group => group.ToList());

        // The lessons at which the cell is actually computed.
        var lessons = new List<int>();

        // The differences of the fraction of correct tokens by steps.
        var fractionByStep = new List<double>();

        // The differences of the margin by steps.
        var marginByStep = new List<double>();

        // The window is walked by the declared numbers, both ends included.
        for (var lesson = spec.WindowFirstLesson; lesson <= spec.WindowLastLesson; lesson++)
        {
            // A step is counted only when both sides gave a full cell.
            if (!signByLesson.TryGetValue(lesson, out var signPoints)
                || !absByLesson.TryGetValue(lesson, out var absPoints)
                || signPoints.Count != pairIds.Count
                || absPoints.Count != pairIds.Count
                || signPoints.Any(point => point.Denominator <= 0)
                || absPoints.Any(point => point.Denominator <= 0))
                continue;

            // The lesson gets into the list of computed steps.
            lessons.Add(lesson);

            // The difference of the fraction: first the mean of the three rows in each arm, then the subtraction.
            fractionByStep.Add(
                signPoints.Average(point => point.Correct / (double)point.Denominator)
                - absPoints.Average(point => point.Correct / (double)point.Denominator));

            // The difference of the margin in the same order.
            marginByStep.Add(
                signPoints.Average(point => point.Margin)
                - absPoints.Average(point => point.Margin));
        }

        // The cell is assembled: it has its own steps and its own count of pair readings, different from them.
        return new NamedCellEffect(
            cellName,
            namePresenceLabel,
            ruleLabel,
            pairIds,
            spec.SignTrainedArmName,
            spec.AbsTrainedArmName,
            lessons,
            fractionByStep,
            marginByStep,
            pairIds.Count * lessons.Count);
    }

    /// <summary>
    /// Derives the label of a contrast FROM THE COORDINATES of two cells. This is the correction
    /// of the historical error of the name: what is measured is the contribution of the factor that
    /// CHANGES between the cells, with a fixed value of the shared factor. The label cannot be
    /// passed in words from outside, so it is no longer possible to name a contrast wrongly.
    /// </summary>
    /// <param name="minuend">The minuend cell.</param>
    /// <param name="subtrahend">The subtrahend cell.</param>
    internal static FactorContrastNaming NameContrast(NamedCellEffect minuend, NamedCellEffect subtrahend)
    {
        // Whether the name factor of the cells matches.
        var sameName = string.Equals(
            minuend.NamePresenceLabel,
            subtrahend.NamePresenceLabel,
            StringComparison.Ordinal);

        // Whether the rule factor of the cells matches.
        var sameRule = string.Equals(minuend.RuleLabel, subtrahend.RuleLabel, StringComparison.Ordinal);

        // A shared rule with different names: the contribution of the NAME is measured.
        if (sameRule && !sameName)
            return new FactorContrastNaming(
                minuend.CellName,
                subtrahend.CellName,
                VariedFactorName,
                VariedFactorRule,
                minuend.RuleLabel,
                true,
                "вклад имени при закреплённом признаке «" + minuend.RuleLabel + "»");

        // A shared name with different rules: the contribution of the RULE is measured.
        if (sameName && !sameRule)
            return new FactorContrastNaming(
                minuend.CellName,
                subtrahend.CellName,
                VariedFactorRule,
                VariedFactorName,
                minuend.NamePresenceLabel,
                true,
                "вклад правила при закреплённом признаке «" + minuend.NamePresenceLabel + "»");

        // Both factors are different: such a difference has no single-factor contribution at all.
        if (!sameName && !sameRule)
            return new FactorContrastNaming(
                minuend.CellName,
                subtrahend.CellName,
                VariedFactorBoth,
                VariedFactorNone,
                string.Empty,
                false,
                "смешанная разница: меняются оба признака, однофакторной подписи нет");

        // Both factors are the same: subtracting such cells is meaningless.
        return new FactorContrastNaming(
            minuend.CellName,
            subtrahend.CellName,
            VariedFactorNone,
            VariedFactorBoth,
            minuend.NamePresenceLabel + " + " + minuend.RuleLabel,
            false,
            "одинаковые координаты: контраст не определён");
    }

    /// <summary>
    /// Computes the means of the cells and the requested contrasts. The labels of the contrasts are derived
    /// from the coordinates of the cells and not accepted in words; the two axes stay separate, and
    /// the helper does not give out a common conclusion "who is more important".
    ///
    /// Before the pointwise subtraction the IDENTIFICATION of the observation is compared: the lesson numbers of the two
    /// cells must match in order, and the number of values of each axis must match
    /// the number of lessons of its cell. Equality of lengths is not enough for this: cells with
    /// lessons [230, 232] and [231, 232] have equal lengths, but position 0 would subtract lesson 231 from
    /// lesson 230. On a mismatch a named refusal is given out, the windows are not silently
    /// intersected, and not a single number is computed.
    /// </summary>
    /// <param name="cells">The assembled semantic cells.</param>
    /// <param name="spec">The specification of the factor breakdown.</param>
    internal static FactorContrastSummary SummarizeCells(
        IReadOnlyList<NamedCellEffect> cells,
        FactorContrastSpec spec)
    {
        // The means of the cells on both axes together with their own denominators.
        var cellMeans = cells
            .Select(cell => new FactorCellMean(
                cell.CellName,
                cell.NamePresenceLabel,
                cell.RuleLabel,
                cell.FractionEffectByStep.Count,
                cell.PairCheckpoints,
                Axis("доля верных знаков", cell.FractionEffectByStep),
                Axis("отступ предпочтения", cell.MarginEffectByStep)))
            .ToList();

        // The actual number of macro steps: it is taken from the first cell, the others are compared with it.
        var macroSteps = cells.Count == 0 ? 0 : cells[0].FractionEffectByStep.Count;

        // The computed contrasts.
        var contrasts = new List<FactorContrastResult>();

        // Each requested contrast is computed separately.
        foreach (var request in spec.Contrasts)
        {
            // The minuend cell is looked up by name.
            var minuend = cells.FirstOrDefault(cell =>
                string.Equals(cell.CellName, request.MinuendCell, StringComparison.Ordinal));

            // The subtrahend cell is looked up in the same way.
            var subtrahend = cells.FirstOrDefault(cell =>
                string.Equals(cell.CellName, request.SubtrahendCell, StringComparison.Ordinal));

            // An absent cell is a refusal and not an empty contrast.
            if (minuend is null || subtrahend is null)
                return new FactorContrastSummary(
                    spec.ExperimentId,
                    UnknownCellRefusal,
                    spec.DeclaredMacroSteps,
                    macroSteps,
                    cellMeans,
                    [],
                    FactorContrastScope,
                    ZeroModelCostNote);

            // Pointwise subtraction requires step series of equal length.
            if (minuend.FractionEffectByStep.Count != subtrahend.FractionEffectByStep.Count
                || minuend.MarginEffectByStep.Count != subtrahend.MarginEffectByStep.Count)
                return new FactorContrastSummary(
                    spec.ExperimentId,
                    CellLengthMismatchRefusal,
                    spec.DeclaredMacroSteps,
                    macroSteps,
                    cellMeans,
                    [],
                    FactorContrastScope,
                    ZeroModelCostNote);

            // The identification of the observation is carried TOGETHER with the value and not restored
            // from the position in the series: only cells computed at one and the same
            // lessons and in one order may be subtracted point by point.
            if (!minuend.MacroLessons.SequenceEqual(subtrahend.MacroLessons)
                // The number of values of each axis must match the number of lessons of ITS OWN cell,
                // otherwise the series of values is shifted relative to its own lesson numbers.
                || minuend.FractionEffectByStep.Count != minuend.MacroLessons.Count
                || minuend.MarginEffectByStep.Count != minuend.MacroLessons.Count
                || subtrahend.FractionEffectByStep.Count != subtrahend.MacroLessons.Count
                || subtrahend.MarginEffectByStep.Count != subtrahend.MacroLessons.Count)
                // The refusal is named by its own identification: the numbers are not given out, the windows are not intersected.
                return new FactorContrastSummary(
                    spec.ExperimentId,
                    CellLessonIdentityMismatchRefusal,
                    spec.DeclaredMacroSteps,
                    macroSteps,
                    cellMeans,
                    [],
                    FactorContrastScope,
                    ZeroModelCostNote);

            // The difference of the fraction of correct tokens by steps.
            var fraction = minuend.FractionEffectByStep
                .Select((value, index) => value - subtrahend.FractionEffectByStep[index])
                .ToList();

            // The difference of the margin by the same steps.
            var margin = minuend.MarginEffectByStep
                .Select((value, index) => value - subtrahend.MarginEffectByStep[index])
                .ToList();

            // The contrast is ready: the label is derived from the coordinates, both axes are side by side.
            contrasts.Add(new FactorContrastResult(
                NameContrast(minuend, subtrahend),
                Axis("доля верных знаков", fraction),
                Axis("отступ предпочтения", margin)));
        }

        // The outcome of the factor breakdown in full.
        return new FactorContrastSummary(
            spec.ExperimentId,
            NoRefusal,
            spec.DeclaredMacroSteps,
            macroSteps,
            cellMeans,
            contrasts,
            FactorContrastScope,
            ZeroModelCostNote);
    }

    /// <summary>
    /// Assembles one axis from a ready series of differences: the mean, the extreme values, the range,
    /// the separate counters of the signs, the sign of the mean, the most frequent sign and its share.
    /// A tie between the directions is recorded as a tie and not as a choice of direction.
    /// </summary>
    /// <param name="axisName">The human-readable name of the axis.</param>
    /// <param name="deltas">The series of differences at the matched points.</param>
    internal static PairedEffectAxis Axis(string axisName, IReadOnlyList<double> deltas)
    {
        // An empty series gives neither a mean nor extreme values: all the numbers are zero.
        if (deltas.Count == 0)
            return new PairedEffectAxis(axisName, 0d, 0d, 0d, 0d, 0, 0, 0, 0, TieMajority, 0d, false);

        // The points with a strictly positive difference.
        var positive = deltas.Count(value => value > 0d);

        // The points with a strictly negative difference.
        var negative = deltas.Count(value => value < 0d);

        // The even ties: they stay in the common denominator and are not removed.
        var zero = deltas.Count - positive - negative;

        // The mean over all the matched points, ties included.
        var mean = deltas.Average();

        // The sign of the mean separately from the most frequent sign: they are not obliged to match.
        var meanSign = mean > 0d ? 1 : mean < 0d ? -1 : 0;

        // The most frequent NON-zero sign; on equality no direction is chosen.
        var majoritySign = positive > negative
            ? PositiveMajority
            : negative > positive
                ? NegativeMajority
                : TieMajority;

        // The share of the most frequent non-zero sign is computed from ALL the matched points.
        var majorityFraction = Math.Max(positive, negative) / (double)deltas.Count;

        // The agreement of the most frequent sign with the sign of the mean is shown separately.
        var agrees = (majoritySign == PositiveMajority && meanSign == 1)
            || (majoritySign == NegativeMajority && meanSign == -1);

        // The axis is assembled in full.
        return new PairedEffectAxis(
            axisName,
            mean,
            deltas.Min(),
            deltas.Max(),
            deltas.Max() - deltas.Min(),
            positive,
            negative,
            zero,
            meanSign,
            majoritySign,
            majorityFraction,
            agrees);
    }

    /// <summary>
    /// A refusal of the comparison: the numbers are not given out at all, the identification of the reason is kept.
    /// A refusal is an identification of the input and not a conclusion about the benefit of the training.
    /// </summary>
    /// <param name="spec">The comparison specification.</param>
    /// <param name="orientation">The human-readable record of the direction of the difference.</param>
    /// <param name="refusalCode">The identification of the reason for the refusal.</param>
    private static PairedEffectSummary Refusal(
        EffectComparisonSpec spec,
        string orientation,
        string refusalCode)
        // Both axes are empty: on a refusal the numeric comparison did not take place.
        => new(
            spec.ComparisonId,
            refusalCode,
            orientation,
            spec.DeclaredWindowLength,
            0,
            [],
            [],
            [],
            0,
            null,
            null,
            TrajectoryNotMeasuredScope,
            spec.PanelHoldoutStatusEstablished,
            spec.PanelIsIndependentHoldout,
            PairedComparisonScope,
            ZeroModelCostNote);

    /// <summary>
    /// Whether the composition and the order of the rows of a point match the fixed list of the panel.
    /// The names IN ORDER and the denominators are checked: without this, reading by the position in
    /// the file would be a guess.
    /// </summary>
    /// <param name="points">The panel readings of one point.</param>
    /// <param name="spec">The comparison specification with the fixed list.</param>
    private static bool MatchesDeclaredPanel(
        IReadOnlyList<LearningReadoutPoint> points,
        EffectComparisonSpec spec)
        // The number of rows, their names in order and their denominators must match all at once.
        => points.Count == spec.OrderedPanel.Count
            && points.Select(point => point.PairId).SequenceEqual(spec.OrderedPanel)
            && points.Select(point => point.Denominator).SequenceEqual(spec.OrderedDenominators);

    /// <summary>Reads an integer array of a saved record by the name of the field.</summary>
    /// <param name="record">The record of one lesson.</param>
    /// <param name="propertyName">The name of the array field.</param>
    private static List<int> ReadIntArray(JsonElement record, string propertyName)
        // The order of the elements is kept as it is: re-sorting is forbidden here.
        => record.GetProperty(propertyName).EnumerateArray().Select(value => value.GetInt32()).ToList();

    /// <summary>Reads an array of numbers with a fractional part by the name of the field.</summary>
    /// <param name="record">The record of one lesson.</param>
    /// <param name="propertyName">The name of the array field.</param>
    private static List<double> ReadDoubleArray(JsonElement record, string propertyName)
        // The order of the elements is kept as it is, the values are not rounded.
        => record.GetProperty(propertyName).EnumerateArray().Select(value => value.GetDouble()).ToList();
}
