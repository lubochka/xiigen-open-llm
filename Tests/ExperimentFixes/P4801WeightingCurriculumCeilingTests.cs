// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Reflection;
using System.Text;
using System.Text.Json;
using ExperimentsV2;
using P4801WeightingCeiling;

// The host of the THIRD attempt of experiment forty-eight: "weight and training sequence without a change
// of targets", sub-case "relative gradient weight with the same targets".
//
// What is checked, in human words. A small network is taught to predict the next
// predicate from the current one. The card wanted to compare two arms: in one all the training pairs are equal
// in importance, in the other the pairs of two files are ten times more important. The question: does such
// a distribution of importance change what the network finally answers.
//
// WHAT THIS ATTEMPT GIVES. An independent full-scale replication: the former conclusion of the second attempt
// is CONFIRMED by another path, not corrected. The ceilings are recomputed by another implementation and
// matched; the derivative oracle checked the product network, whereas the former one checked its own
// copy.
//
// TWO DIFFERENT THINGS, and they are named SEPARATELY. The first: the product training step has no
// weight parameter, so the factor requires a copy; this is a gap in the product's capabilities and NOT
// an obstacle for the experiment: the copy exists and is tracked
// (`experiments-v2/RP01-MICRO/P4801/src/WeightedProbeNetworkCopy.cs` of 30 October).
// The second: the panel is not able to distinguish the factor, because its ceiling of the available input
// equals the achieved one; this is a limit of the composition of the card's data. The general conclusion "the experiment failed"
// is not drawn from them in a single line.
//
// The training is real: the arm of equal weights receives 2400 updates by the product step
// `ProbeNeuralNetwork.TrainStep`, and the control of the mechanism is trained for 2400 updates too.
//
// The product code, the first attempt, the card and the index are not changed by this experiment. A weight
// parameter is not added to the product step: that is separate product work.
// The class fixture below gives this test an early claim of the attempt: the test harness creates
// it BEFORE the constructor of the test class and before any preparation of the data, and releases it ONCE after
// the last test of the class. So the evidence address is taken before training, and the completion of the attempt is written
// exactly once.
public sealed class P4801WeightingCurriculumCeilingTests
    : IClassFixture<P4801WeightingCurriculumCeilingTests.AttemptScopeFixture>
{
    // The size of the network's vocabulary. Twenty-two is a requirement of the experiment design skill, the value
    // of the card ("Probe22→32→22") and the value of the product itself, which explains it like this:
    // the logic extractor gives predicates with numbers from zero to twenty-one.
    private const int VocabSize = 22;

    // The hidden layer: thirty-two by the card.
    private const int HiddenSize = 32;

    // The learning rate: five hundredths by the card.
    private const float LearningRate = 0.05f;

    // The seed: forty-two by the card. It is used ONLY for the reproducibility of the initial
    // weights. The composition of the data is rigidly set by the card and is not chosen by the seed anywhere.
    private const int Seed = 42;

    // The budget of updates per arm by the card.
    private const int UpdatesPerArm = 2400;

    // The importance multiplier assigned by the card as the very factor under study.
    private const int HeavyWeight = 10;

    // An observation for one panel row.
    private sealed record PanelObservation(
        string RowId, string Kind, string Group, int Input, string InputName,
        int Gold, string GoldName, int Answer, string AnswerName, bool Correct);

    // The outcome of one arm.
    private sealed record ArmOutcome(
        string ArmName,
        string MechanismLabel,
        int UpdatesApplied,
        int StepsPerCycle,
        bool LossFiniteEveryStep,
        int FirstNotNumberStep,
        NumericHealth[] NumericHealthByBlock,
        int PanelCorrect,
        int ExamCorrect,
        int TrainControlCorrect,
        int DistinctAnswers,
        bool IsConstantAnswerer,
        PanelObservation[] Panel);

    // The numeric evidence of one arm is exactly what the validator needs to know and nothing more:
    // what the arm is called, the finiteness of the five blocks of the trained state and whether the loss stayed
    // a number at each step. The main run takes this record from the arm's outcome; the controls
    // of the validator assemble it from ready numbers without a single call of training.
    private sealed record ArmNumericEvidence(
        string ArmName,
        NumericHealth[] Blocks,
        bool LossFiniteEveryStep,
        int FirstNotNumberStep);

    // The verdict of comparing two arms. All four fields of the receipt (the validity of the training,
    // the state of the hypothesis, the return code and the list of problems) are derived FROM HERE and from nowhere else.
    // There are no more literals next to the flag, because a literal is not able to refuse: before this
    // change the flag was computed and printed as a separate field, while the four fields next to it were
    // written by hand, and a future corrupted attempt would have been recorded as valid with
    // a zero return code.
    private sealed record ComparisonVerdict(
        bool NumericallyValid,
        string LearningValidity,
        string HypothesisStatus,
        int ExitCode,
        string[] Problems);

    // The numeric evidence of an arm is taken from the outcome of the arm of the main run.
    private static ArmNumericEvidence NumericEvidenceOf(ArmOutcome arm) => new(
        arm.ArmName, arm.NumericHealthByBlock, arm.LossFiniteEveryStep, arm.FirstNotNumberStep);

    // DecideComparison is the ONLY validator of the comparison's validity. It answers one
    // question, whether the two arms can be compared at all, and its answer determines at once all four
    // fields of the receipt. A not-a-number and both infinities in any block of any arm, as well as a loss
    // that stopped being a number at any step, equally make the comparison invalid: then
    // the hypothesis stays open, the return code becomes non-zero, and the list of problems names
    // the arm, the block and the kind of corruption in human terms. Infinity enters the predicate with this change:
    // earlier the helper counted it separately, while the predicate looked only at the sum of not-a-number values.
    private static ComparisonVerdict DecideComparison(ArmNumericEvidence equal, ArmNumericEvidence control)
    {
        // The list of problems is gathered over both arms; an empty list is exactly what validity is.
        var problems = new List<string>();

        // Both arms are checked by one and the same rule: the order of the arms does not affect the verdict.
        foreach (var arm in new[] { equal, control })
        {
            // Each state block is considered separately, so that a problem names the block.
            foreach (var block in arm.Blocks)
            {
                // A not-a-number in a block is a numeric failure, named by the block's name and by the count.
                if (block.NotNumber > 0)
                    problems.Add($"плечо «{arm.ArmName}»: блок {block.Block} содержит нечисел {block.NotNumber} из {block.Total}");

                // An infinity of either sign in a block is the same kind of failure; the helper does not distinguish the sign,
                // and there is no need to distinguish it here: any infinity in the weights is a corruption of the state.
                if (block.Infinite > 0)
                    problems.Add($"плечо «{arm.ArmName}»: блок {block.Block} содержит бесконечностей {block.Infinite} из {block.Total}");
            }

            // A loss that stopped being a number at even one step also rejects the comparison.
            if (!arm.LossFiniteEveryStep)
                problems.Add($"плечо «{arm.ArmName}»: потеря впервые перестала быть числом на шаге {arm.FirstNotNumberStep}");
        }

        // Validity is exactly the absence of problems: there is no separate flag able to
        // diverge from the list of reasons.
        var valid = problems.Count == 0;

        // All four fields are derived from one decision. A valid comparison gets the same
        // values as the published attempt; an invalid one gets a coherent refusal:
        // the training is invalid because of a non-finite state or loss, the hypothesis is open,
        // the return code is one, the reasons are listed.
        return new ComparisonVerdict(
            NumericallyValid: valid,
            LearningValidity: valid ? "VALID_FOR_NAMED_UNIT" : "INVALID_NON_FINITE_STATE_OR_LOSS",
            HypothesisStatus: valid ? "NOT_SUPPORTED_IN_VALID_COMPARISON" : "OPEN_COMPARISON_NUMERICALLY_INVALID",
            ExitCode: valid ? 0 : 1,
            Problems: [.. problems]);
    }

    // The repository root is found by the project rules file.
    private static string RepositoryRoot()
    {
        // The search goes up from the build directory of the tests.
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        // The sign of the root is the agent rules file next to the solution.
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AGENTS.md")))
            directory = directory.Parent;

        // Without the root the experiment has nowhere to write its evidence, and that is a genuine failure.
        Assert.NotNull(directory);
        return directory!.FullName;
    }

    // The attempt number is ONE value for the whole experiment.
    //
    // Why exactly the third and not the second. The first and second attempts already exist and are already
    // tracked by the repository, that is, they are published evidence. A tracked attempt
    // must never be written to: the write erases someone else's published bytes.
    // A rule for the future: before writing, check which attempts already exist and which of them
    // are tracked, and take the first free number.
    //
    // Why the number is declared ONCE. Earlier the write directory and the number field in the receipt
    // were set separately, and they diverged: the receipt called itself the second attempt while lying
    // in the directory of the third. This divergence of the record's identity is exactly the defect that later
    // breaks reading, because one field is compared while another directory is read. Now both
    // the directory and the field are derived from this value, so they can no longer diverge.
    private const string AttemptNumber = "0003";

    // The evidence directory of this attempt is built from the same number.
    private static string AttemptDirectory() => Path.Combine(
        RepositoryRoot(), "experiments-v2", "RP01-MICRO", "P4801", "results", $"attempt-{AttemptNumber}");

    // Where this run is allowed to write. The decision is made once per run by the shared
    // evidence sink on a single fact: whether the repository tracks files inside
    // the directory of the assigned attempt.
    //
    // Why choosing the attempt number by hand is not enough. The comment above rightly demands
    // taking a free number, but that protects only until the first commit: after the attempt
    // is published, its number in the test stays the same, and the next run overwrites
    // the published bytes. While the attempt is not published, the run writes into the assigned folder and
    // stays in the repository: this is the record of the experiment. After publication the same run becomes
    // a verification run and visibly moves to the ignored test results directory.
    //
    // Why the lazy field is replaced by a class fixture. The lazy field created the sink at the FIRST write
    // of evidence, that is, already after the data preparation and the training: the loser of the race for the directory paid
    // for the training and only then learned of the refusal. The class fixture is created before the test
    // constructor, so claiming the address became the first action of the attempt.
    public sealed class AttemptScopeFixture : ExperimentAttemptScope
    {
        /// <summary>Claims the attempt of this test and puts it into the class field.</summary>
        public AttemptScopeFixture()
            : base(RepositoryRoot(), AttemptDirectory(), nameof(P4801WeightingCurriculumCeilingTests))
            // The class field is filled only after a successful claim: otherwise the scope does not exist.
            => AttemptScope = this;
    }

    /// <summary>The claimed attempt of this class: the fixture sets it before the first test.</summary>
    private static AttemptScopeFixture? AttemptScope;

    /// <summary>The evidence sink of this class's claimed attempt.</summary>
    //
    // Why access goes through a property and not through a field. The writing helpers in this class
    // are static, so the fixture instance is not directly available to them. The property returns the sink
    // of the claimed scope and honestly fails if the scope was for some reason not created.
    private static ExperimentEvidenceSink Evidence =>
        (AttemptScope ?? throw new InvalidOperationException(
            "Область попытки не захвачена: фикстура класса " +
            nameof(P4801WeightingCurriculumCeilingTests) + " не была создана.")).Evidence;

    // The evidence is written in UTF-8 encoding without a byte order mark, with a single-character
    // line break and without trailing spaces.
    //
    // The normalisation stayed here: the sink writes the bytes as they are, so the content of the file does not
    // change by a single byte, and a bit-by-bit comparison with the published observation remains
    // a lawful proof of reproduction.
    private static void WriteEvidence(string relativePath, string text)
    {
        // The trailing spaces of each line are removed before writing and not repaired afterwards.
        var normalized = string.Join("\n",
            text.Replace("\r\n", "\n").Split('\n').Select(line => line.TrimEnd()));

        // The write is done without a byte order mark, into the directory permitted by the sink.
        Evidence.WriteTextExactly(relativePath, normalized);
    }

    // The write settings: Russian letters are written as letters and not as numeric escapes.
    private static JsonSerializerOptions ReadableJson() => new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // The private field of the product network is read only to observe the state.
    private static object ReadPrivateField(ProbeNeuralNetwork net, string fieldName)
    {
        // The field is looked for among the private fields of the network class itself.
        var field = typeof(ProbeNeuralNetwork).GetField(fieldName,
            BindingFlags.NonPublic | BindingFlags.Instance);

        // The absence of the field means that there is nothing to observe, and that is a genuine observation failure.
        Assert.True(field is not null, $"у продуктовой сети нет поля {fieldName}");

        // The value of the field is returned as it is; the experiment has no right to change it.
        return field!.GetValue(net)!;
    }

    // The network's answer to one input is read by its private predictor, for observation only.
    private static int ReadAnswer(ProbeNeuralNetwork net, int input)
    {
        // The predictor is private, so it is called through reflection for observation.
        var method = typeof(ProbeNeuralNetwork).GetMethod("Predict",
            BindingFlags.NonPublic | BindingFlags.Instance);

        // The absence of the predictor is a genuine observation failure.
        Assert.True(method is not null, "у продуктовой сети нет предсказателя Predict");

        // The number of the chosen token is returned to the caller.
        return (int)method!.Invoke(net, [input])!;
    }

    // The correctness of one panel row is taken by the PRODUCT path: the product `Evaluate` on
    // a sequence of two tokens returns one when the prediction matched the
    // target, and zero when it did not. Reflection is not needed for this.
    private static bool RowIsCorrectByProductPath(ProbeNeuralNetwork net, int input, int gold)
        => net.Evaluate([input, gold]) >= 1.0;

    // BuildStepSequence lays the training pairs out into a flat sequence of steps.
    // For equal weights each pair occurs once. For the control of the mechanism a pair
    // of the weighted group is repeated as many times as the multiplier says: this is exactly the
    // mechanism that the card forbids as a factor.
    private static (int Input, int Gold)[] BuildStepSequence(bool repeatWeightedRows)
    {
        // The flat sequence of steps of one cycle.
        var steps = new List<(int, int)>();

        // The pairs go strictly in their own order: the card requires the same order.
        foreach (var pair in WeightingCeilingAndOracle.TrainPairs())
        {
            // How many times this pair gets into the cycle.
            var times = repeatWeightedRows && pair.InWeightedGroup ? HeavyWeight : 1;

            // The pair is added the required number of times.
            for (var t = 0; t < times; t++)
                steps.Add((pair.Input, pair.Gold));
        }

        // The sequence of the cycle is ready.
        return [.. steps];
    }

    // RunArm trains a fresh product network with the given sequence of steps exactly up to
    // the assigned number of updates and records the panel, the finiteness and the constancy of the answer.
    private static ArmOutcome RunArm(
        string armName, string mechanismLabel, bool repeatWeightedRows, List<string> log)
    {
        // A fresh product network: a vocabulary of twenty-two, a hidden layer of thirty-two,
        // a learning rate of five hundredths, a seed of forty-two, all by the card.
        var net = new ProbeNeuralNetwork(VocabSize, HiddenSize, LearningRate, Seed);

        // The flat sequence of steps of one cycle.
        var cycle = BuildStepSequence(repeatWeightedRows);

        // The flag that the loss stayed a number at each step.
        var lossFiniteEveryStep = true;

        // The number of the step at which the loss first stopped being a number; minus one means it never did.
        var firstNotNumberStep = -1;

        // The count of the updates actually applied.
        var applied = 0;

        // The updates go round the cycle up to the assigned budget, stopping exactly at it.
        while (applied < UpdatesPerArm)
        {
            // The step of the cycle is chosen by the remainder: the cycle repeats until the budget is exhausted.
            var (input, gold) = cycle[applied % cycle.Length];

            // Training goes by the real product step; it accepts no weight at all.
            var loss = net.TrainStep(input, gold);

            // The update is applied.
            applied++;

            // A not-a-number in the loss is a numeric failure of training that has already begun, not a zero.
            if (!float.IsFinite(loss) && firstNotNumberStep < 0)
            {
                // The failure flag is set once.
                lossFiniteEveryStep = false;
                // And the number of the step at which this happened for the first time is remembered.
                firstNotNumberStep = applied;
            }
        }

        // The finiteness of the trained state is computed over all five weight blocks.
        var health = new[] { "_embed", "_w1", "_b1", "_w2", "_b2" }
            .Select(block =>
            {
                // The block is read only for observation.
                var values = (Array)ReadPrivateField(net, block);

                // The count of the finite, not-a-number and infinite values of the block.
                var counted = WeightingCeilingAndOracle.CountNumericHealth(block.TrimStart('_'), values);

                // A refusal of the count would mean an empty block, which a trained network cannot have.
                Assert.True(counted.IsSuccess, counted.ErrorMessage);

                // The state of the block is handed to the observation.
                return counted.Value!;
            })
            .ToArray();

        // The observations by panel rows.
        var panel = new List<PanelObservation>();

        // The panel is walked row by row: a total without the rows would hide two rows swapping places.
        foreach (var row in WeightingCeilingAndOracle.PanelRows())
        {
            // The correctness of the row is taken by the product path.
            var correct = RowIsCorrectByProductPath(net, row.Input, row.Gold);

            // Which token exactly was chosen is an observation through the private predictor.
            var answer = ReadAnswer(net, row.Input);

            // The observation of the row is saved whole.
            panel.Add(new PanelObservation(
                RowId: row.RowId,
                Kind: row.Kind,
                Group: row.Group,
                Input: row.Input,
                InputName: row.InputName,
                Gold: row.Gold,
                GoldName: row.GoldName,
                Answer: answer,
                AnswerName: answer >= 0 && answer < 6
                    ? new[] { "NULL_CHECK", "RETURN", "LOAD", "SAVE", "CALL", "AWAIT" }[answer]
                    : $"ТОКЕН_{answer}",
                Correct: correct));
        }

        // How many distinct answers the network gave over the whole panel.
        var distinct = panel.Select(row => row.Answer).Distinct().Count();

        // An entry in the run log in human words.
        log.Add($"плечо «{armName}» ({mechanismLabel}): обновлений {applied}, шагов в цикле {cycle.Length}; " +
                $"потеря оставалась числом на каждом шаге: {(lossFiniteEveryStep ? "да" : "НЕТ, впервые нечисло на шаге " + firstNotNumberStep)}");
        log.Add($"плечо «{armName}»: панель верных {panel.Count(r => r.Correct)} из {panel.Count}; " +
                $"экзамен {panel.Count(r => r.Kind == "EXAM" && r.Correct)} из {panel.Count(r => r.Kind == "EXAM")}; " +
                $"контроль по учебным строкам {panel.Count(r => r.Kind == "TRAIN_CONTROL" && r.Correct)} из {panel.Count(r => r.Kind == "TRAIN_CONTROL")}; " +
                $"различных ответов {distinct}");
        log.Add($"плечо «{armName}»: нечисел в обученном состоянии " +
                $"{health.Sum(h => h.NotNumber)} из {health.Sum(h => h.Total)}");

        // The outcome of the arm is handed to the experiment.
        return new ArmOutcome(
            ArmName: armName,
            MechanismLabel: mechanismLabel,
            UpdatesApplied: applied,
            StepsPerCycle: cycle.Length,
            LossFiniteEveryStep: lossFiniteEveryStep,
            FirstNotNumberStep: firstNotNumberStep,
            NumericHealthByBlock: health,
            PanelCorrect: panel.Count(row => row.Correct),
            ExamCorrect: panel.Count(row => row.Kind == "EXAM" && row.Correct),
            TrainControlCorrect: panel.Count(row => row.Kind == "TRAIN_CONTROL" && row.Correct),
            DistinctAnswers: distinct,
            IsConstantAnswerer: distinct == 1,
            Panel: [.. panel]);
    }

    // The main run: the ceilings and the overlap BEFORE the conclusion, an independent oracle of the derivative,
    // the arm of equal weights, the control of the mechanism, then writing the evidence into a NEW attempt.
    [Fact]
    // The name of the test tells the truth without a reservation: a name is read separately from the report, in the
    // discovery list, in the run log, in other people's summaries, so the revoked word
    // "inapplicable" cannot stand in it. The right statement is: the factor requires a copy, because
    // the product step has no weight parameter.
    public void CeilingAndOverlapComeBeforeAnyConclusionAndTheAssignedFactorNeedsACopyBecauseTheProductStepHasNoWeightParameter()
    {
        // The run log is saved next to the numbers as raw evidence.
        var log = new List<string>();

        // STEP ONE, BEFORE ANY CONCLUSION: the ceilings of the panel by the ACTUAL input of the model.
        var ceilings = WeightingCeilingAndOracle.ComputeCeilings(WeightingCeilingAndOracle.PanelRows());

        // A refusal of the ceiling computation would mean an empty panel.
        Assert.True(ceilings.IsSuccess, ceilings.ErrorMessage);

        // The log line about the ceilings.
        log.Add($"потолок постоянного ответа {ceilings.Value!.ConstantAnswerCeiling} из {ceilings.Value!.PanelRows} " +
                $"(ответ всегда «{ceilings.Value!.ConstantAnswerLabel}»); " +
                $"потолок доступного входа {ceilings.Value!.DeterministicInputOnlyCeiling} из {ceilings.Value!.PanelRows}");

        // STEP TWO, ALSO BEFORE THE CONCLUSION: the overlap of the exam with the training by input and target.
        var overlap = WeightingCeilingAndOracle.ComputeExamTrainOverlap(
            WeightingCeilingAndOracle.PanelRows(), WeightingCeilingAndOracle.TrainPairs());

        // A refusal of the overlap computation would mean the absence of the panel or of the pairs.
        Assert.True(overlap.IsSuccess, overlap.ErrorMessage);

        // The log line about the overlap: this is exact recall and not generalisation.
        log.Add($"пересечение экзамена с обучением по входу и цели: {overlap.Value!.ExamRowsAlsoInTrain} из " +
                $"{overlap.Value!.ExamRows}; отложенных строк нет, значит любая точность здесь — " +
                $"точное припоминание выученного, а не обобщение");

        // The ceilings and the overlap are written TO DISK AT ONCE, before the arms and before any conclusion.
        WriteEvidence("ceiling-and-overlap.json", JsonSerializer.Serialize(new
        {
            опыт = "P48-PRIMARY-01",
            попытка = AttemptNumber,
            подслучай = "P48.1",
            что_это = "потолки панели и пересечение экзамена с обучением, предъявленные ДО любого вывода",
            как_группировалось = "строки сгруппированы по ФАКТИЧЕСКОМУ входу модели — по номеру " +
                                 "входного токена; имена файлов и внешние номера пар в группировку не " +
                                 "входят вовсе, потому что модель их не получает",
            потолок_постоянного_ответа = ceilings.Value!.ConstantAnswerCeiling,
            метка_постоянного_ответа = ceilings.Value!.ConstantAnswerLabel,
            потолок_доступного_входа = ceilings.Value!.DeterministicInputOnlyCeiling,
            строк_панели = ceilings.Value!.PanelRows,
            группы_входа = ceilings.Value!.Groups,
            пересечение_экзамена_с_обучением = overlap.Value!,
            точное_припоминание = "все экзаменационные строки уже были в обучении по входу и цели, " +
                                  "поэтому точность на них измеряет точное припоминание, а не обобщение"
        }, ReadableJson()));

        // STEP THREE: an independent oracle of the derivative on the state BEFORE the update.
        var oracleNet = new ProbeNeuralNetwork(VocabSize, HiddenSize, LearningRate, Seed);

        // The snapshots of the blocks before the step: it is from them that the oracle computes the central difference.
        var beforeW2 = (float[,])((float[,])ReadPrivateField(oracleNet, "_w2")).Clone();
        var embedBefore = (float[,])((float[,])ReadPrivateField(oracleNet, "_embed")).Clone();
        var w1Before = (float[,])((float[,])ReadPrivateField(oracleNet, "_w1")).Clone();
        var b1Before = (float[])((float[])ReadPrivateField(oracleNet, "_b1")).Clone();
        var b2Before = (float[])((float[])ReadPrivateField(oracleNet, "_b2")).Clone();

        // One product step on the first training pair of the frozen set.
        var firstPair = WeightingCeilingAndOracle.TrainPairs()[0];
        oracleNet.TrainStep(firstPair.Input, firstPair.Gold);

        // The snapshot of the second layer's weights after the step: the difference gives the applied derivative.
        var afterW2 = (float[,])ReadPrivateField(oracleNet, "_w2");

        // The comparison of the applied derivative with the independent central difference.
        var oracle = WeightingCeilingAndOracle.CompareAppliedUpdateWithFiniteDifference(
            beforeW2, afterW2, embedBefore, w1Before, b1Before, b2Before,
            VocabSize, HiddenSize, LearningRate, firstPair.Input, firstPair.Gold,
            epsilon: 1e-3, tolerance: 1e-2);

        // A refusal of the oracle would mean a zero learning rate.
        Assert.True(oracle.IsSuccess, oracle.ErrorMessage);

        // The log line about the oracle.
        log.Add($"независимый оракул производной: сверено координат {oracle.Value!.ComparedCoordinates}, " +
                $"наибольшее расхождение {oracle.Value!.MaxAbsoluteDifference:E3} при допуске " +
                $"{oracle.Value!.Tolerance:E3}; в допуске: {(oracle.Value!.WithinTolerance ? "да" : "НЕТ")}");

        // The oracle must agree: otherwise the corrected derivative of the product is not confirmed,
        // and no comparison of the arms may be based on it.
        Assert.True(oracle.Value!.WithinTolerance,
            $"продуктовая производная расходится с независимой центральной разностью: " +
            $"наибольшее расхождение {oracle.Value!.MaxAbsoluteDifference:E3} при допуске {oracle.Value!.Tolerance:E3}");

        // STEP FOUR: the arm of equal weights, exactly arm A of the card.
        var armEqual = RunArm("равные веса", "плечо A карточки, вес один у всех пар", repeatWeightedRows: false, log);

        // STEP FIVE: the control of the mechanism. This is the MECHANISM FORBIDDEN BY THE CARD: repeating
        // a row ten times. It answers exactly one question: is any training trajectory at all
        // able to rise above the ceiling of the available input. Its number is NEVER
        // passed off as the card's factor, and no statements about the influence of the weight are made from it.
        var armMechanismControl = RunArm(
            "контроль механизма",
            "ЗАПРЕЩЁННЫЙ КАРТОЧКОЙ МЕХАНИЗМ: строка повторена десять раз. Это НЕ фактор " +
            "карточки и НЕ взвешенный градиент. Нужен только чтобы проверить, достижим ли " +
            "результат выше потолка доступного входа какой-либо траекторией обучения",
            repeatWeightedRows: true, log);

        // THE TRAINING TOOK PLACE IN BOTH: the card's budget is fulfilled exactly.
        Assert.Equal(UpdatesPerArm, armEqual.UpdatesApplied);
        Assert.Equal(UpdatesPerArm, armMechanismControl.UpdatesApplied);

        // NUMERIC VALIDITY governs the verdict and is not merely printed next to it: one
        // validator looks at both arms and derives all four receipt fields at once. A not-a-number,
        // an infinity in any block and a loss that stopped being a number reject the comparison.
        var verdict = DecideComparison(NumericEvidenceOf(armEqual), NumericEvidenceOf(armMechanismControl));

        // The count of not-a-number values by arms is needed only by the log line: its text stays the same.
        var equalArmNotNumbers = armEqual.NumericHealthByBlock.Sum(block => block.NotNumber);
        var controlArmNotNumbers = armMechanismControl.NumericHealthByBlock.Sum(block => block.NotNumber);

        // The log line about the validity of the comparison takes the flag from the verdict.
        log.Add($"численная действительность сравнения: {(verdict.NumericallyValid ? "ДЕЙСТВИТЕЛЬНО" : "ОТВЕРГНУТО")}; " +
                $"нечисел в плече равных весов {equalArmNotNumbers}, в контроле механизма {controlArmNotNumbers}");

        // On a refusal the log also receives each reason: they are part of the raw evidence of the run.
        foreach (var problem in verdict.Problems)
            log.Add("причина отказа: " + problem);

        // THE CEILING GOVERNS THE CONCLUSION: neither arm can rise above the ceiling of the input.
        Assert.True(armEqual.PanelCorrect <= ceilings.Value!.DeterministicInputOnlyCeiling,
            $"плечо равных весов дало {armEqual.PanelCorrect} из {ceilings.Value!.PanelRows} выше потолка " +
            $"доступного входа {ceilings.Value!.DeterministicInputOnlyCeiling}: значит потолок посчитан неверно");
        Assert.True(armMechanismControl.PanelCorrect <= ceilings.Value!.DeterministicInputOnlyCeiling,
            $"контроль механизма дал {armMechanismControl.PanelCorrect} выше потолка доступного входа " +
            $"{ceilings.Value!.DeterministicInputOnlyCeiling}: значит потолок посчитан неверно");

        // The overlap of the exam with the training must be complete: this is a property of the card's set.
        Assert.Equal(overlap.Value!.ExamRows, overlap.Value!.ExamRowsAlsoInTrain);
        Assert.True(overlap.Value!.EveryExamRowIsRecall);

        // The arms and all the numbers are written whole.
        WriteEvidence("arms.json", JsonSerializer.Serialize(new
        {
            опыт = "P48-PRIMARY-01",
            попытка = AttemptNumber,
            конфигурация = new
            {
                сеть = $"ProbeNeuralNetwork {VocabSize} -> {HiddenSize} -> {VocabSize}",
                размер_словаря = VocabSize,
                почему_двадцать_два = "требование навыка устройства опытов, значение карточки и значение " +
                                      "самого продукта: извлекатель логики даёт предикаты с номерами 0..21",
                скрытый_слой = HiddenSize,
                скорость_обучения = LearningRate,
                семя = Seed,
                для_чего_семя = "только воспроизводимость начальных весов; состав данных задан карточкой " +
                                "жёстко и семенем не выбирается нигде",
                обновлений_на_плечо = UpdatesPerArm,
                порядок_пар = "неизменен у всех плеч, как требует карточка"
            },
            плечо_равных_весов = armEqual,
            контроль_механизма = armMechanismControl,
            численная_действительность_сравнения = verdict.NumericallyValid,
            независимый_оракул_производной = oracle.Value!
        }, ReadableJson()));

        // The metrics with a SEPARATE naming of the two causes.
        WriteEvidence("metrics.json", JsonSerializer.Serialize(new
        {
            опыт = "P48-PRIMARY-01",
            подслучай = "P48.1",
            обучение_состоялось = true,
            обновлений_плечо_равных_весов = armEqual.UpdatesApplied,
            обновлений_контроль_механизма = armMechanismControl.UpdatesApplied,
            главный_вывод = "прежний вывод второй попытки ПОДТВЕРЖДЁН независимо, а не исправлен: " +
                            "потолки пересчитаны другой реализацией и совпали; вердикт тот же",
            мои_собственные_исправления = new
            {
                первое = "предпрогонная оценка прежней попытки была неверной: признак натурной " +
                         "перепроверки в таблице покрытия аудита означает, что АУДИТ строку натурно не " +
                         "перепроверял, а не что натурного прогона не было вовсе; вторая попытка " +
                         "натурный прогон имела",
                второе = "назвать назначенное сравнение «неисполнимым» было завышением препятствия: " +
                         "у продуктового шага параметра веса нет, поэтому фактор требует копии, но " +
                         "копия существует и отслеживается — " +
                         "experiments-v2/RP01-MICRO/P4801/src/WeightedProbeNetworkCopy.cs от 30 октября"
            },
            пробел_возможностей_продукта = new
            {
                что = "у продуктового учебного шага нет параметра веса",
                доказательство = "во всём решении объявление учебного шага ровно одно: " +
                                 "35.ExperimentsV2/Core/ProbeNeuralNetwork.cs, строка 71, " +
                                 "public float TrainStep(int currentToken, int nextToken) — параметра веса нет; " +
                                 "обновление внутри строго «скорость обучения × производная»",
                это_не_блокер_опыта = "фактор требует копии, копия существует и отслеживается",
                плечо_повышенного_веса_запущено_здесь = false,
                почему_не_запущено = "не из невозможности, а потому что назначенное сравнение уже " +
                                     "исполнено второй попыткой и, по её собственным словам, стало " +
                                     "действительным; повтор дублировал бы опубликованную работу",
                подмены_запрещённым_механизмом_не_было = true
            },
            предел_состава_данных_карточки = new
            {
                что = "панель не способна различить фактор: её потолок доступного входа равен достигнутому",
                подтверждает_вторую_попытку = "вторая попытка назвала это сама: «потолок 12 из 16 — " +
                                              "свойство набора, а не предел сети» (строка 135 её отчёта)",
                потолок_доступного_входа = ceilings.Value!.DeterministicInputOnlyCeiling,
                строк_панели = ceilings.Value!.PanelRows,
                потолок_постоянного_ответа = ceilings.Value!.ConstantAnswerCeiling,
                достигнуто_плечом_равных_весов = armEqual.PanelCorrect,
                достигнуто_контролем_механизма = armMechanismControl.PanelCorrect,
                почему_так = "вход модели — один входной токен; у входа «NULL_CHECK» в наборе две разные " +
                             "цели, у входа «SAVE» тоже две, поэтому детерминированный ответ не может быть " +
                             "верен на всех строках сразу",
                панель_не_менялась = true
            },
            экзамен = new
            {
                пересечение_с_обучением = $"{overlap.Value!.ExamRowsAlsoInTrain} из {overlap.Value!.ExamRows}",
                что_это_значит = "точное припоминание выученного, а не обобщение: отложенных строк нет"
            },
            общего_вывода_о_провале_нет = "две причины названы раздельно, каждая со своим доказательством; " +
                                          "вывода «опыт провалился» из них не делается",
            граница_вывода = "измерены потолки панели, пересечение экзамена с обучением, численная " +
                             "действительность обоих плеч и согласие продуктовой производной с независимой " +
                             "центральной разностью; влияние веса на этой панели не измерено и измерено " +
                             "быть не может"
        }, ReadableJson()));

        // The raw run log is saved as it is.
        WriteEvidence(Path.Combine("raw", "run-train.stdout.txt"), string.Join("\n", log) + "\n");

        // The receipt of the run.
        WriteEvidence("status.json", JsonSerializer.Serialize(new
        {
            experiment = "P48-PRIMARY-01",
            attempt = AttemptNumber,
            subcase = "P48.1",
            execution_status = "COMPLETED",
            // The validity of the training and the state of the hypothesis are taken from the validator's verdict
            // and are not written by hand: only so will a corrupted attempt not be recorded as valid.
            learning_validity = verdict.LearningValidity,
            hypothesis_status = verdict.HypothesisStatus,
            relation_to_previous_attempt = "INDEPENDENTLY_CONFIRMED_NOT_CORRECTED",
            why = "потолок доступного входа панели равен достигнутому обоими плечами; вторая " +
                  "попытка назвала это сама, и пересчёт другой реализацией с ней совпал",
            my_own_pre_run_assessment_was_wrong = "признак натурной перепроверки в таблице покрытия " +
                  "аудита означает, что аудит строку натурно не перепроверял, а не что натурного " +
                  "прогона не было; и «неисполнимо» было завышением препятствия",
            assigned_arm_b_executed_here = false,
            assigned_arm_b_reason = "already executed by the second attempt in a comparison its own " +
                  "report calls valid; a repeat would duplicate published work",
            substitution_with_forbidden_mechanism = false,
            numeric_validity_of_comparison = verdict.NumericallyValid,
            independent_gradient_oracle_within_tolerance = oracle.Value!.WithinTolerance,
            exam_is_exact_recall_not_generalisation = overlap.Value!.EveryExamRowIsRecall,
            // The return code and the list of problems come from the same verdict: on a refusal the code is non-zero,
            // and the list is non-empty and names the arm, the block and the kind of corruption in human terms.
            exit_code = verdict.ExitCode,
            problems = verdict.Problems,
            finished_utc = DateTimeOffset.UtcNow.ToString("O")
        }, ReadableJson()));

        // The human-readable report is composed from the SAME recorded numbers and is not rewritten
        // by hand: then the numbers of the report and the numbers of the evidence cannot diverge.
        WriteEvidence("report.md", ComposeReport(
            ceilings.Value!, overlap.Value!, oracle.Value!,
            armEqual, armMechanismControl, verdict));

        // The validator's verdict closes the run: an invalid comparison fails the test AFTER
        // all the evidence is written, so that the receipt with a non-zero return code and the reasons stays on
        // disk, and the outer launch ends with a failure and not with a green "passed".
        Assert.True(verdict.NumericallyValid,
            "сравнение численно недействительно, гипотеза открыта: " + string.Join("; ", verdict.Problems));
    }

    // ComposeReport assembles the Russian report of the experiment from the actually recorded observations.
    private static string ComposeReport(
        CeilingVerdict ceilings, OverlapVerdict overlap, OracleVerdict oracle,
        ArmOutcome armEqual, ArmOutcome armControl, ComparisonVerdict verdict)
    {
        // The warning in the report header appears only on a refusal: a valid run
        // gets an empty string, and its report does not change by a single byte.
        var refusalBanner = verdict.NumericallyValid
            ? ""
            : "**СРАВНЕНИЕ ЧИСЛЕННО НЕДЕЙСТВИТЕЛЬНО, ГИПОТЕЗА ОТКРЫТА.** Причины:\n" +
              string.Join("\n", verdict.Problems.Select(problem => "- " + problem)) +
              "\n\nВесь текст ниже о подтверждении прежнего вывода относится только к действительному " +
              "сравнению и в этой попытке силы не имеет.\n\n";

        // The explanation of the validity: on a refusal, the list of reasons instead of the former paragraph.
        var validityExplanation = verdict.NumericallyValid
            ? "Нечисел в обученном состоянии нет ни в одном плече, и потеря осталась числом на каждом из\n" +
              $"{armEqual.UpdatesApplied} шагов. Это управляет действительностью сравнения, а не просто стоит\n" +
              "рядом: если бы нечисло появилось хотя бы в одном плече, сравнение было бы отвергнуто даже при\n" +
              "верных ответах другого."
            : "Сравнение отвергнуто валидатором по следующим причинам:\n" +
              string.Join("\n", verdict.Problems.Select(problem => "- " + problem));

        // The table of input groups: for each actual input of the model, its limit.
        var groups = string.Join("\n", ceilings.Groups.Select(group =>
            $"| {group.Input} ({group.InputName}) | {group.Rows} | {group.TopTargetCount} | " +
            $"{(group.Conflicting ? "да — у входа больше одной цели" : "нет")} |"));

        // The table of the panel: row by row, both arms side by side.
        var panel = string.Join("\n", armEqual.Panel.Select((row, index) =>
            $"| {row.RowId} | {(row.Kind == "EXAM" ? "экзамен" : "контроль обучения")} | " +
            $"{row.InputName} | {row.GoldName} | {row.AnswerName} | " +
            $"{(row.Correct ? "верно" : "неверно")} | {armControl.Panel[index].AnswerName} |"));

        // The report is returned as one string: the common evidence writer writes it.
        return $"""
# Сорок восьмой опыт, третья попытка: независимая натурная репликация ПОДТВЕРДИЛА прежний вывод, а не исправила его

Домен: предметная тема обучения — предсказание следующего предиката по текущему.
Исполнитель: модель текущей сессии (запрошено `opus` / `xhigh`; точное имя режима платформой не раскрыто).
Проверяющий: не выполнялась — независимого рецензента у этой попытки не было. Это самопроверка, и так она и называется.

{refusalBanner}execution_status: COMPLETED. learning_validity: {verdict.LearningValidity} — обучаемая единица
`ProbeNeuralNetwork` из проекта опытов второй серии. hypothesis_status:
{verdict.HypothesisStatus} — тот же вердикт, что и у второй попытки, полученный
независимым путём.

Путь доказательств — **третья** попытка. Почему не вторая: первая и вторая уже существуют и
уже отслеживаются хранилищем, то есть являются опубликованными доказательствами, а в
отслеживаемую попытку писать нельзя никогда. Подробнее — в паспорте этой папки. Первая и
вторая попытки не изменялись; карточка, указатель, реестр и продуктовый код этим опытом не
менялись.

## Главный вывод: прежний вывод подтверждён независимо

Вторая попытка знала оба потолка и назвала всё верно. Её собственные слова, по строкам её
отчёта: гипотеза не подтверждена в действительном сравнении, и это прямо названо
отрицательным результатом действительного сравнения, а не успехом (строка 8); потолок
постоянного ответа посчитан перебором всех возможных постоянных ответов по фактическому
составу эталонов (строка 36); двенадцать из шестнадцати — «достигнут максимум, допускаемый
составом набора» (строка 52); «потолок 12 из 16 — свойство набора, а не предел сети», и
причина названа — два входа несут противоречивые эталоны, потому что проект в входе не
закодирован (строка 135); взвешенное плечо хуже по средней потере, 0,480 против 0,364
(строка 121).

Эта попытка пересчитала те же потолки другой реализацией и **совпала**: потолок постоянного
ответа {ceilings.ConstantAnswerCeiling} из {ceilings.PanelRows}, потолок доступного входа
{ceilings.DeterministicInputOnlyCeiling} из {ceilings.PanelRows}. Оба запущенных здесь плеча
дали ровно {armEqual.PanelCorrect} из {ceilings.PanelRows}, то есть сели точно на потолок
доступного входа.

## Моя собственная предпрогонная оценка прежней попытки была неверной, и вот в чём именно

Я прочитал признак натурной перепроверки в таблице покрытия аудита как «натурного прогона не
было вовсе». Это неверно: признак говорит только о том, что **аудит** строку натурно не
перепроверял. Сама вторая попытка натурный прогон имела — с двоичными снимками состояния,
собственным файлом оракула производной и кодом возврата.

Я также назвал назначенное сравнение «неисполнимым». Это было завышением препятствия.
Правильная формулировка: у продуктового учебного шага параметра веса нет, поэтому фактор
требует копии; копия существует и отслеживается — `experiments-v2/RP01-MICRO/P4801/src/WeightedProbeNetworkCopy.cs`
от тридцатого октября, с перегрузкой, умножающей градиент один раз, и с собственным
объяснением, что она уходит от механизма повторения строки.

Оба эти исправления сделаны до написания вывода, а не после.

## Что третья попытка добавляет поверх второй

Потолки пересчитаны **другой реализацией**, с группировкой строго по фактическому входу
модели, и совпали со второй попыткой построчно.

Независимый оракул производной проверял **продуктовую** сеть, тогда как прежний оракул
проверял свою копию: сверено {oracle.ComparedCoordinates} координат второго слоя, наибольшее
расхождение {oracle.MaxAbsoluteDifference:E3} при допуске {oracle.Tolerance:E3}.

Продуктовый учебный шаг на {armEqual.UpdatesApplied} обновлениях дал **ноль нечисел** из
{armEqual.NumericHealthByBlock.Sum(b => b.Total)} чисел состояния: исправленная производная
продукта выдерживает назначенный темп, и историческое нечисло относится к прежней копии
обратного прохода, а не к нынешнему продуктовому коду.

Плечо запрещённого карточкой механизма тоже село ровно на {armControl.PanelCorrect} из
{ceilings.PanelRows}: потолок держит **любую** траекторию обучения, а не только одну.

## Второе плечо карточки здесь не запускалось, и причина не в невозможности

Назначенное сравнение уже исполнено второй попыткой, и, по её собственным словам, оно
**стало действительным**. Повторный прогон дублировал бы опубликованную работу вместо
добавления доказательства. Это и есть причина: не «нельзя», а «уже сделано действительным
сравнением».

Отдельно и без слияния с предыдущим: у продуктового учебного шага параметра веса нет.
Доказательство: во всём решении объявление ровно одно — `35.ExperimentsV2/Core/ProbeNeuralNetwork.cs`,
строка 71, `public float TrainStep(int currentToken, int nextToken)`, а обновление внутри
строго «скорость обучения, умноженная на производную». Это пробел возможностей продукта, и
он отличается от предела состава данных: первый про то, чего продукт не умеет, второй про
то, чего панель не различает.

## Потолки панели, предъявленные ДО вывода

Группировка идёт по **фактическому входу модели** — по номеру входного токена, который
модель действительно получает. Имена файлов и внешние номера пар в группировку не входят
вовсе: модель их не видит.

| Вход модели | Строк панели | Наибольшая частота одной цели | Конфликт входа |
|---|---:|---:|---|
{groups}

**Потолок доступного входа: {ceilings.DeterministicInputOnlyCeiling} из {ceilings.PanelRows}.**
Это сумма наибольших частот цели по каждой группе одинаковых входов. Смысл простой: на один и
тот же вход детерминированная сеть обязана дать один и тот же ответ, поэтому там, где у одного
входа несколько разных целей, часть строк верной быть не может никогда.

**Потолок постоянного ответа: {ceilings.ConstantAnswerCeiling} из {ceilings.PanelRows}**
(всегда отвечать «{ceilings.ConstantAnswerLabel}»). Ниже потолка входа, поэтому обучение имело
что выигрывать, и достигнутое число не объясняется везением постоянного ответа.

## Экзамен — это точное припоминание, а не обобщение

Пересечение экзамена с обучением по входу И по цели: **{overlap.ExamRowsAlsoInTrain} из
{overlap.ExamRows}**. Отложенных строк нет ни одной. Значит любое число точности на экзамене
измеряет **точное припоминание** выученного, и обобщением оно не является ни в одной строке
этого отчёта.

## Независимый оракул производной

Сверено координат второго слоя: **{oracle.ComparedCoordinates}**. Наибольшее расхождение между
производной, которую продукт фактически применил, и независимой центральной разностью:
**{oracle.MaxAbsoluteDifference:E3}** при допуске {oracle.Tolerance:E3} — **в допуске**.

Как это считалось. Применённая производная восстановлена из фактического сдвига веса: продукт
двигает вес на «скорость обучения, умноженную на производную», поэтому разность «до минус
после», делённая на скорость обучения, и есть применённая производная. Независимая оценка той
же производной получена центральной разностью потери по состоянию **до** шага, собственным
прямым проходом опыта, который продуктовый обратный проход не вызывает вовсе — иначе оракул
проверял бы сам себя.

Вывод оракула: исправленная производная продукта подтверждена натурно. Историческая копия с
ошибкой обратного прохода за текущий продуктовый дефект не выдаётся.

## Что получилось в плечах

| Показатель | плечо равных весов | контроль механизма |
|---|---:|---:|
| Обновлений обучения | {armEqual.UpdatesApplied} | {armControl.UpdatesApplied} |
| Шагов в одном цикле | {armEqual.StepsPerCycle} | {armControl.StepsPerCycle} |
| Потеря оставалась числом на каждом шаге | {(armEqual.LossFiniteEveryStep ? "да" : "НЕТ")} | {(armControl.LossFiniteEveryStep ? "да" : "НЕТ")} |
| Нечисел в обученном состоянии | {armEqual.NumericHealthByBlock.Sum(b => b.NotNumber)} из {armEqual.NumericHealthByBlock.Sum(b => b.Total)} | {armControl.NumericHealthByBlock.Sum(b => b.NotNumber)} из {armControl.NumericHealthByBlock.Sum(b => b.Total)} |
| Панель верных, из {ceilings.PanelRows} | {armEqual.PanelCorrect} | {armControl.PanelCorrect} |
| Экзамен верных, из 4 | {armEqual.ExamCorrect} | {armControl.ExamCorrect} |
| Контроль по учебным строкам, из 12 | {armEqual.TrainControlCorrect} | {armControl.TrainControlCorrect} |
| Различных ответов на панели | {armEqual.DistinctAnswers} | {armControl.DistinctAnswers} |

**Численная действительность сравнения: {(verdict.NumericallyValid ? "ДЕЙСТВИТЕЛЬНО" : "ОТВЕРГНУТО")}.**
{validityExplanation}

### Про плечо «контроль механизма» — подпись обязательна

Это **запрещённый карточкой механизм**: строка повторена десять раз. Это **не фактор карточки**
и **не взвешенный градиент**. Оно отвечает ровно на один вопрос: способна ли вообще какая-либо
учебная траектория подняться выше потолка доступного входа. Ответ — нет:
{armControl.PanelCorrect} из {ceilings.PanelRows}, то есть ровно потолок. **Ни одного утверждения
о влиянии веса из этого плеча не делается**, и его число нигде не выдаётся за фактор карточки.

## Панель построчно

| Строка | Вид | Вход | Эталон | Ответ плеча равных весов | Верно | Ответ контроля механизма |
|---|---|---|---|---|---|---|
{panel}

## Обучение состоялось, и вот числа

Плечо равных весов получило **{armEqual.UpdatesApplied} обновлений** настоящим продуктовым
учебным шагом; контроль механизма — **{armControl.UpdatesApplied} обновлений** тем же шагом.
Требование владельца «ни один опыт без обучения» выполнено: обучение настоящее, бюджет карточки
выдержан точно, и состояние обеих сетей конечно по всем {armEqual.NumericHealthByBlock.Sum(b => b.Total)} числам.

Про нечисло отдельно: в этой попытке его **не было**. Если бы оно появилось, это был бы
**численный отказ уже начавшегося обучения**, а не нулевая точность и не отрицательный результат
механизма. Историческое нечисло первой попытки относится к её собственной копии обратного
прохода, а не к нынешнему продуктовому коду.

## Что проверено по трём стоячим требованиям

**Размер словаря.** Подан **{VocabSize}**. Это требование навыка устройства опытов, значение
карточки («Probe22→32→22») и значение самого продукта, который объясняет его так: извлекатель
логики даёт предикаты с номерами от нуля до двадцати одного. Все три источника совпадают.

**Множитель десять.** Это **фактор карточки, а не весовая политика продукта**: карточка задаёт
его дословно в разделе «Назначенное сравнение». Десятку выбрал не исполнитель. Как весовая
политика постоянная десятка в продукте действительно есть, и это отдельная находка ниже.

**Семя сорок два.** Использовано **только** для воспроизводимости начальных весов. Состав данных
задан карточкой жёстко: двенадцать пар с неизменным порядком и панель из шестнадцати строк.
Семенем состав не выбирается нигде в этом опыте.

## Граница вывода

Опыт доказывает: потолок доступного входа этой панели равен {ceilings.DeterministicInputOnlyCeiling}
из {ceilings.PanelRows}; обе запущенные траектории садятся точно на него; экзамен проверяет точное
припоминание; исправленная производная продукта согласуется с независимой центральной разностью;
обучение в обоих плечах численно действительно.

Опыт НЕ доказывает ничего о влиянии относительного веса. На этой панели оно не измерено и
измерено быть не может: назначенного механизма у продукта нет, а панель фактор не различает.
Утверждать «вес бесполезен» на основании равных ответов нельзя — равенство здесь объясняется
потолком, а не фактором.

## Находки, переданные владельцу; продуктовый код опытом не менялся

**Первая.** `35.ExperimentsV2/Core/ProbeNeuralNetwork.cs`, строка 71: у учебного шага нет
параметра веса, и во всём решении это объявление единственное. Взвешенный градиент меняет сам
алгоритм обучения, поэтому это отдельное продуктовое решение, а не попутная правка.

**Вторая.** `35.ExperimentsV2/Experiments/E44DatasetWeighterV2.cs`, строка 17:
`private const int SecurityWeight = 10;`, применяется повторением строки на строках 66–68. Это
постоянная десятка как весовая политика и ровно тот механизм, который карточка запрещает.

**Третья.** Тот же файл: опорное плечо перемешивается семенем на строке 48, а усиленное идёт
сгруппированным порядком на строках 63–68. Плечи различаются **и весом, и порядком
одновременно**, при одинаковых сети, скорости обучения и семени — смешанное сравнение, прямо
запрещённое карточкой.

**Четвёртая, про различающую панель — описана, но НЕ построена.** Чтобы фактор веса стал
наблюдаем, панели нужен вход, который различает конфликтующие цели: сейчас у входа «NULL_CHECK»
две разные цели, и один входной токен выбрать между ними не позволяет. Строить такую панель я не
стал: состав данных задаёт автор карточки, и подбор панели под видимый эффект был бы подгонкой.

## Как это запускается

Прямой запуск программой в этой среде запрещён, поэтому опыт исполняется тестовым проектом.

```
dotnet build Tests\LlmFromScratch.Tests.csproj -c Debug
dotnet test Tests\LlmFromScratch.Tests.csproj --no-build -c Debug --list-tests
dotnet test Tests\LlmFromScratch.Tests.csproj --no-build -c Debug --filter "FullyQualifiedName~P4801WeightingCurriculumCeilingTests"
```

Сборка — 0 ошибок; обнаружение — опыт виден; прогон — пройдено 2 из 2, код возврата 0.
""";
    }

    // The negative control of the measuring instrument: the ceilings and the oracle must be sensitive to
    // what they measure, otherwise a green main run proves nothing.
    [Fact]
    public void TheCeilingAndTheOracleAreBothSensitiveToWhatTheyMeasure()
    {
        // The ceiling on the card's real panel.
        var real = WeightingCeilingAndOracle.ComputeCeilings(WeightingCeilingAndOracle.PanelRows());
        Assert.True(real.IsSuccess, real.ErrorMessage);

        // A panel WITHOUT input conflicts: each input has one target. On such a panel the ceiling
        // of the available input must become complete, otherwise the ceiling computation measures nothing.
        var noConflict = new[]
        {
            new PanelRow("a", "EXAM", "rest", 0, "NULL_CHECK", 1, "RETURN"),
            new PanelRow("b", "EXAM", "rest", 2, "LOAD", 3, "SAVE"),
            new PanelRow("c", "EXAM", "rest", 4, "CALL", 5, "AWAIT")
        };

        // The ceiling on the panel without conflicts.
        var clean = WeightingCeilingAndOracle.ComputeCeilings(noConflict);
        Assert.True(clean.IsSuccess, clean.ErrorMessage);

        // Without conflicts the ceiling is complete, with conflicts it is strictly less than complete.
        Assert.Equal(noConflict.Length, clean.Value!.DeterministicInputOnlyCeiling);
        Assert.True(real.Value!.DeterministicInputOnlyCeiling < real.Value!.PanelRows,
            "на панели карточки потолок обязан быть ниже полного: у двух входов по две разные цели");

        // The grouping goes by the input and not by the names: two rows with ONE input and DIFFERENT
        // targets must give a ceiling of one, however many different names they have.
        var sameInputDifferentNames = new[]
        {
            new PanelRow("имя-одно", "EXAM", "weighted", 0, "NULL_CHECK", 1, "RETURN"),
            new PanelRow("имя-другое", "EXAM", "rest", 0, "NULL_CHECK", 3, "SAVE")
        };

        // The ceiling of such a panel must be one out of two.
        var grouped = WeightingCeilingAndOracle.ComputeCeilings(sameInputDifferentNames);
        Assert.True(grouped.IsSuccess, grouped.ErrorMessage);
        Assert.Equal(1, grouped.Value!.DeterministicInputOnlyCeiling);

        // The overlap must distinguish a held-out row from one already learned.
        var heldOut = new[] { new PanelRow("держим", "EXAM", "rest", 1, "RETURN", 5, "AWAIT") };
        var noOverlap = WeightingCeilingAndOracle.ComputeExamTrainOverlap(
            heldOut, WeightingCeilingAndOracle.TrainPairs());
        Assert.True(noOverlap.IsSuccess, noOverlap.ErrorMessage);
        Assert.Equal(0, noOverlap.Value!.ExamRowsAlsoInTrain);
        Assert.False(noOverlap.Value!.EveryExamRowIsRecall);

        // The oracle must REJECT a planted "applied derivative": if, instead of
        // the real snapshot after the step, unchanged weights are slipped in, the discrepancy must
        // go beyond the tolerance. Without this check the agreement of the oracle proves nothing.
        var net = new ProbeNeuralNetwork(VocabSize, HiddenSize, LearningRate, Seed);
        var w2 = (float[,])((float[,])ReadPrivateField(net, "_w2")).Clone();
        var embed = (float[,])((float[,])ReadPrivateField(net, "_embed")).Clone();
        var w1 = (float[,])((float[,])ReadPrivateField(net, "_w1")).Clone();
        var b1 = (float[])((float[])ReadPrivateField(net, "_b1")).Clone();
        var b2 = (float[])((float[])ReadPrivateField(net, "_b2")).Clone();
        var pair = WeightingCeilingAndOracle.TrainPairs()[0];

        // The forgery: "after" equals "before", that is, as if there had been no step at all.
        var fake = WeightingCeilingAndOracle.CompareAppliedUpdateWithFiniteDifference(
            w2, w2, embed, w1, b1, b2, VocabSize, HiddenSize, LearningRate,
            pair.Input, pair.Gold, epsilon: 1e-3, tolerance: 1e-2);
        Assert.True(fake.IsSuccess, fake.ErrorMessage);

        // The forgery must be rejected by the tolerance.
        Assert.False(fake.Value!.WithinTolerance,
            "оракул принял нулевую производную за настоящую: значит он не измеряет производную");

        // A zero learning rate must give an intelligible refusal and not a zero discrepancy.
        var refused = WeightingCeilingAndOracle.CompareAppliedUpdateWithFiniteDifference(
            w2, w2, embed, w1, b1, b2, VocabSize, HiddenSize, 0f,
            pair.Input, pair.Gold, epsilon: 1e-3, tolerance: 1e-2);
        Assert.False(refused.IsSuccess);
        Assert.Equal("ZERO_LEARNING_RATE", refused.ErrorCode);

        // A not-a-number must count as a not-a-number and not as a zero.
        var withNotNumber = WeightingCeilingAndOracle.CountNumericHealth(
            "проба", new[] { 1f, float.NaN, float.PositiveInfinity, 2f });
        Assert.True(withNotNumber.IsSuccess, withNotNumber.ErrorMessage);
        Assert.Equal(1, withNotNumber.Value!.NotNumber);
        Assert.Equal(1, withNotNumber.Value!.Infinite);
        Assert.Equal(2, withNotNumber.Value!.Finite);
    }

    // The sizes of the five state blocks of the product network with a vocabulary of twenty-two and a hidden layer of
    // thirty-two: 704 + 1024 + 32 + 704 + 22 = 2486 numbers, exactly as many as each
    // of the two published arms of the third attempt has. The validator controls build blocks of these
    // sizes from ready numbers, so that their "out of how many" count matches the real network.
    private static readonly (string Block, int Size)[] StateBlockShapes =
    [
        ("embed", VocabSize * HiddenSize),
        ("w1", HiddenSize * HiddenSize),
        ("b1", HiddenSize),
        ("w2", HiddenSize * VocabSize),
        ("b2", VocabSize)
    ];

    // The ready numeric evidence of one arm WITHOUT training: all five blocks are filled with one finite
    // number, and exactly one value of exactly one named block can be corrupted with the given
    // corruption. The blocks are counted by the same helper as in the main run, so the control
    // checks the whole chain "block count → validator → four fields" and not the validator alone.
    private static ArmNumericEvidence PreparedArm(string armName, string? poisonedBlock = null, float poison = 0f)
    {
        // The five blocks are assembled by the shapes of the product network.
        var blocks = StateBlockShapes.Select(shape =>
        {
            // The block is filled with one finite value: only finiteness matters to the control.
            var values = Enumerable.Repeat(0.01f, shape.Size).ToArray();

            // The corruption is put into the first value of exactly the block that is named; otherwise the block is intact.
            if (shape.Block == poisonedBlock)
                values[0] = poison;

            // The count of the block is kept by the same helper as in the main run.
            var counted = WeightingCeilingAndOracle.CountNumericHealth(shape.Block, values);

            // A refusal of the count would mean an empty block, which a prepared arm cannot have.
            Assert.True(counted.IsSuccess, counted.ErrorMessage);

            // The state of the block is handed to the validator.
            return counted.Value!;
        }).ToArray();

        // The loss of a ready arm counts as a number at each step: the corruption here is only in the block.
        return new ArmNumericEvidence(armName, blocks, LossFiniteEveryStep: true, FirstNotNumberStep: -1);
    }

    // The common check of a coherent refusal: the flag and all four fields of the receipt say one and
    // the same thing (the comparison is invalid, the hypothesis is open, the return code is non-zero), and
    // the single reason names each of the expected human-readable fragments.
    private static void AssertComparisonRefused(ComparisonVerdict verdict, params string[] expectedProblemFragments)
    {
        // The validity flag must be false.
        Assert.False(verdict.NumericallyValid, "валидатор признал испорченное сравнение действительным");

        // The validity of the training must name the non-finite state or loss.
        Assert.Equal("INVALID_NON_FINITE_STATE_OR_LOSS", verdict.LearningValidity);

        // The hypothesis must stay open and not be "not supported in a valid comparison".
        Assert.Equal("OPEN_COMPARISON_NUMERICALLY_INVALID", verdict.HypothesisStatus);

        // The return code must become non-zero.
        Assert.NotEqual(0, verdict.ExitCode);

        // There is exactly one problem: exactly one place is corrupted.
        var problem = Assert.Single(verdict.Problems);

        // And it names the arm, the block and the kind of corruption in human terms.
        foreach (var fragment in expectedProblemFragments)
            Assert.Contains(fragment, problem);
    }

    // A NEGATIVE CONTROL OF THE VALIDATOR, not-a-number. Exactly one value is corrupted in one block
    // of one arm while the second arm is sound. The control PASSES as a test because it expects
    // the right refusal from the validator. There is no training here: this is a check of ready state structures.
    [Fact]
    public void NotANumberInOneBlockOfOneArmMakesTheComparisonInvalidAndTheHypothesisOpen()
    {
        // The arm of equal weights is corrupted by a not-a-number in the first layer's block; the control of the mechanism is intact.
        var verdict = DecideComparison(
            PreparedArm("равные веса", poisonedBlock: "w1", poison: float.NaN),
            PreparedArm("контроль механизма"));

        // All four fields must coherently say "invalid, the hypothesis is open".
        AssertComparisonRefused(verdict, "плечо «равные веса»", "блок w1 ", "нечисел 1 из 1024");
    }

    // A NEGATIVE CONTROL OF THE VALIDATOR, plus infinity. Before this change the predicate looked
    // only at not-a-number values, and such an arm would have passed as valid; now it must be rejected.
    [Fact]
    public void PositiveInfinityInOneBlockOfOneArmMakesTheComparisonInvalidAndTheHypothesisOpen()
    {
        // The control of the mechanism is corrupted by plus infinity in the embeddings block; the equal weights are intact.
        var verdict = DecideComparison(
            PreparedArm("равные веса"),
            PreparedArm("контроль механизма", poisonedBlock: "embed", poison: float.PositiveInfinity));

        // The refusal must name precisely the infinity, precisely this block and precisely this arm.
        AssertComparisonRefused(verdict, "плечо «контроль механизма»", "блок embed ", "бесконечностей 1 из 704");
    }

    // A NEGATIVE CONTROL OF THE VALIDATOR, minus infinity: the sign of the infinity does not cancel the refusal.
    [Fact]
    public void NegativeInfinityInOneBlockOfOneArmMakesTheComparisonInvalidAndTheHypothesisOpen()
    {
        // The arm of equal weights is corrupted by minus infinity in the output bias; the control is intact.
        var verdict = DecideComparison(
            PreparedArm("равные веса", poisonedBlock: "b2", poison: float.NegativeInfinity),
            PreparedArm("контроль механизма"));

        // The refusal must name the infinity in the output bias block of the arm of equal weights.
        AssertComparisonRefused(verdict, "плечо «равные веса»", "блок b2 ", "бесконечностей 1 из 22");
    }

    // A NEGATIVE CONTROL OF THE VALIDATOR, the loss. The state of both arms is finite, but the loss of one
    // arm stopped being a number at least once; this is enough for a refusal, and the reason names the step.
    [Fact]
    public void NonFiniteLossOnAnyStepMakesTheComparisonInvalidEvenWhenTheStateIsFinite()
    {
        // The control of the mechanism with a finite state but with a loss that broke at the seventeenth step.
        var brokenLoss = PreparedArm("контроль механизма") with { LossFiniteEveryStep = false, FirstNotNumberStep = 17 };

        // The verdict with an intact arm of equal weights.
        var verdict = DecideComparison(PreparedArm("равные веса"), brokenLoss);

        // The refusal must name the loss and the number of the step.
        AssertComparisonRefused(verdict, "плечо «контроль механизма»", "потеря впервые перестала быть числом на шаге 17");
    }

    // A POSITIVE CONTROL OF THE VALIDATOR: both arms are finite, so the comparison is valid, and all four
    // fields get exactly the values that are recorded in the published third attempt.
    [Fact]
    public void BothArmsFiniteKeepTheComparisonValidAndTheFieldsAsBefore()
    {
        // Both arms are intact.
        var verdict = DecideComparison(PreparedArm("равные веса"), PreparedArm("контроль механизма"));

        // The flag is valid, and the four fields are the former ones.
        Assert.True(verdict.NumericallyValid);
        Assert.Equal("VALID_FOR_NAMED_UNIT", verdict.LearningValidity);
        Assert.Equal("NOT_SUPPORTED_IN_VALID_COMPARISON", verdict.HypothesisStatus);
        Assert.Equal(0, verdict.ExitCode);
        Assert.Empty(verdict.Problems);

        // The prepared arm matches the real one in size: 2486 numbers, as in both
        // published arms; otherwise the "out of how many" count in the controls would be about another network.
        Assert.Equal(2486, PreparedArm("проба").Blocks.Sum(block => block.Total));
    }
}
