// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of the contract "the formula memory answers with a refusal when the formula was
// not taught": the transfer queue row "native formula memory and an explicit 'I do not know'"
// (number R32-EX in the plan file
// docs/plans/replanning-possible-diffs/fixes-based-on-experiments/99-new-learning-consumer-transfer-addenda-2026-10-29.md).
//
// What is checked here, in human terms. The project has a small trainable
// mechanism, the formula memory. It is taught with whole records of the form "Revenue minus
// Cost equals Profit", it remembers the correspondence "left side → right
// side", and then, given the left side, returns the right one. The question of this check is
// simple: what does it answer when such a formula has never been shown to it.
//
// What was broken. The memory itself answered honestly: "there is no match, there is no
// value". But the executor wrapper threw away the match flag and still
// returned a SUCCESSFUL result to the calling side, inside which lay
// an empty value. That is, "I do not know such a formula" and "I learned such a formula"
// came under one and the same successful envelope. The difference was hidden in the answer
// field, which by its declared form cannot be empty at all, and
// the compiler was silenced about this with an exclamation mark.
//
// Why this is worse than an honest refusal. The calling side has to reinvent
// the flag "was I given an answer", and each consumer invents it in its own way.
// This is exactly what the twenty-ninth experiment did: it introduced its own fields
// "answered" and "the value is empty", because from the result of the unit itself
// not knowing could not be told apart from a learned answer.
//
// Where the data is taken from. From the twenty-ninth experiment
// (experiments-v2/RP01-MICRO/P2901) without changes: four formulas, ten
// queries, a second arm with cyclically shifted right sides.
//
// The budget. Two real trainings of four lessons each, eight lessons in total. The panel
// of ten queries for each arm is computed ONCE for the whole class: twenty
// calls to the executor. Plus one separate call with a query made of spaces,
// which is not part of the panel and is counted separately. In total 8 lessons and 21 readings.
// Not a single disk access, not a single neural edit of weights, not a single preference
// pair, not a single external model.
//
// What this coverage does NOT prove. It does not prove that the mechanism can
// derive new formulas: all eight answerable queries match the learned
// left sides, and the right answer here is an exact return of what was learned. Generalisation to
// an unseen formula is zero here, and the arm with the shift shows this directly.
// The cost of the new refusal envelope is not measured here.

using AgentInfrastructure;
using AgentInfrastructure.Logical;

namespace LlmFromScratch.Tests.ExperimentFixes;

// One row of the panel: what was asked and what the executor answered.
public sealed record ExpressionPanelRow(
    // The name of the arm: B is the real right sides, C the shifted ones.
    string Arm,
    // The short name of the query; it repeats the names from the twenty-ninth experiment.
    string QueryId,
    // The kind of query: exact, with a different placement of spaces, or unknown.
    string Kind,
    // The text of the query itself.
    string Query,
    // Whether the result envelope came back successful.
    bool IsSuccess,
    // The refusal code; a successful envelope has it empty.
    string ErrorCode,
    // The answer value; a refusal has none at all.
    string? Output,
    // The confidence; it is read only from a successful envelope.
    double? Confidence,
    // How many warnings a successful envelope brought.
    int WarningsCount);

// The shared panel. xUnit creates it once for the whole test class, so
// the assigned budget of trainings and readings is spent exactly once.
public sealed class ExpressionMemoryPanel
{
    // The four formulas of the experiment with the real right sides.
    public static readonly string[] TrueLessons =
    [
        "Revenue - Cost = Profit",
        "Assets - Liabilities = Equity",
        "Price * Quantity = Revenue",
        "Profit / Revenue = Margin"
    ];

    // The same four left sides, but the right sides are cyclically shifted by one step.
    // This is a negative control: if the answer is taken from the learned memory, it
    // must change entirely.
    public static readonly string[] ShiftedLessons =
    [
        "Revenue - Cost = Equity",
        "Assets - Liabilities = Revenue",
        "Price * Quantity = Margin",
        "Profit / Revenue = Profit"
    ];

    // The ten queries of the panel: four exact ones, four with a different placement
    // of spaces and two about formulas that were not in the lessons.
    private static readonly (string QueryId, string Kind, string Query)[] Queries =
    [
        ("q-exact-f1",   "exact",   "Revenue - Cost ="),
        ("q-exact-f2",   "exact",   "Assets - Liabilities ="),
        ("q-exact-f3",   "exact",   "Price * Quantity ="),
        ("q-exact-f4",   "exact",   "Profit / Revenue ="),
        ("q-format-f1",  "format",  "Revenue-Cost ="),
        ("q-format-f2",  "format",  "Assets-Liabilities ="),
        ("q-format-f3",  "format",  "Price*Quantity ="),
        ("q-format-f4",  "format",  "Profit/Revenue ="),
        ("q-unknown-u1", "unknown", "Revenue+Cost ="),
        ("q-unknown-u2", "unknown", "Price/Quantity =")
    ];

    // The expected right sides for the eight answerable queries of arm B, written out
    // literally. They are not taken from the answer itself, otherwise the check would compare
    // the answer with itself.
    public static readonly string[] ExpectedTrueAnswers =
    [
        "Profit", "Equity", "Revenue", "Margin",
        "Profit", "Equity", "Revenue", "Margin"
    ];

    // The panel of the arm with the real right sides.
    public IReadOnlyList<ExpressionPanelRow> ArmB { get; }

    // The panel of the arm with the shifted right sides.
    public IReadOnlyList<ExpressionPanelRow> ArmC { get; }

    // A separate reading of a query made only of spaces on the already trained arm B.
    public ExpressionPanelRow EmptyQueryRow { get; }

    // How many lessons were actually passed into training.
    public int LessonsUsed { get; }

    // How many times the executor was actually called.
    public int ExecuteCalls { get; private set; }

    public ExpressionMemoryPanel()
    {
        // The first real training: four lessons with correct right sides.
        var armB = ExpressionCompletionUnit.Train(TrueLessons);
        Assert.True(armB.IsSuccess, armB.ErrorMessage);

        // The second real training: the same left sides, shifted right sides.
        var armC = ExpressionCompletionUnit.Train(ShiftedLessons);
        Assert.True(armC.IsSuccess, armC.ErrorMessage);

        // Eight lessons in total: exactly the training budget assigned by the plan.
        LessonsUsed = TrueLessons.Length + ShiftedLessons.Length;

        // Ten readings on the first arm.
        ArmB = BuildPanel("B", armB.Value!);

        // Ten readings on the second arm.
        ArmC = BuildPanel("C", armC.Value!);

        // The eleventh reading of the first arm: a query made only of spaces. It is counted
        // separately from the panel and is not part of the assigned twenty readings.
        EmptyQueryRow = Execute("B", "q-blank", "blank", "   ", armB.Value!);

        // The assigned budget is spent exactly, without a quiet expansion: eight
        // lessons, twenty panel readings and one separate reading of an empty query.
        Assert.Equal(8, LessonsUsed);
        Assert.Equal(21, ExecuteCalls);
    }

    // Runs the ten queries of the panel through an already trained executor.
    private List<ExpressionPanelRow> BuildPanel(string arm, ExpressionCompletionUnit unit)
    {
        var rows = new List<ExpressionPanelRow>(Queries.Length);
        foreach (var (queryId, kind, query) in Queries)
            rows.Add(Execute(arm, queryId, kind, query, unit));
        return rows;
    }

    // One call to the executor; the result is recorded as it is, without editing.
    private ExpressionPanelRow Execute(
        string arm,
        string queryId,
        string kind,
        string query,
        ExpressionCompletionUnit unit)
    {
        // The reading counter is kept explicitly so that the budget in the report is a measured one.
        ExecuteCalls++;

        // The query envelope is assembled exactly as the neighbouring checks of this unit
        // assemble it.
        var request = new LogicalUnitRequest<string>(
            "transfer-expression-memory-refusal",
            ExpressionCompletionUnit.Id,
            ExpressionCompletionUnit.Role,
            ExpressionCompletionUnit.DomainTag,
            query,
            new LogicalExecutionFlags(),
            new Dictionary<string, object>());

        // The executor is synchronous inside, so the waiting here is deterministic.
        var result = unit.ExecuteAsync(request).GetAwaiter().GetResult();

        // A refusal has no answer value at all, so only those fields are read
        // that really exist for a refusal.
        return new ExpressionPanelRow(
            arm,
            queryId,
            kind,
            query,
            result.IsSuccess,
            result.ErrorCode,
            result.IsSuccess ? result.Value!.Output : null,
            result.IsSuccess ? result.Value!.Confidence : null,
            result.IsSuccess ? result.Value!.Warnings.Length : 0);
    }
}

public sealed class ExpressionMemoryLearningContractTests
    : IClassFixture<ExpressionMemoryPanel>
{
    // The refusal code assigned by the transfer plan for the case "the formula is not in memory".
    private const string NotInMemoryCode = "EXPRESSION_NOT_IN_MEMORY";

    private readonly ExpressionMemoryPanel _panel;

    public ExpressionMemoryLearningContractTests(ExpressionMemoryPanel panel)
        => _panel = panel;

    // ── The main check of the transfer ──────────────────────────────────────────
    // An unfamiliar formula must come back as a refusal, not as a successful empty answer.
    [Fact]
    public void UnknownFormula_IsTypedRefusal()
    {
        var row = _panel.ArmB.Single(r => r.QueryId == "q-unknown-u1");

        Assert.False(
            row.IsSuccess,
            $"Формула '{row.Query}' в уроках не встречалась, поэтому результат " +
            "обязан быть отказом, а не успешным конвертом.");
        Assert.Null(row.Output);
    }

    // The refusal must carry a readable reason code, not simply be unsuccessful.
    [Fact]
    public void UnknownFormula_RefusalCarriesTypedCode()
    {
        var row = _panel.ArmB.Single(r => r.QueryId == "q-unknown-u1");

        Assert.Equal(NotInMemoryCode, row.ErrorCode);
    }

    // A query made only of spaces is the same not knowing, with the same reason code.
    [Fact]
    public void EmptyQuery_IsTypedRefusal()
    {
        var row = _panel.EmptyQueryRow;

        Assert.False(
            row.IsSuccess,
            "Запрос без формулы не даёт оснований для ответа и обязан быть отказом.");
        Assert.Equal(NotInMemoryCode, row.ErrorCode);
    }

    // No successful envelope has the right to carry an empty answer value:
    // the answer field is declared in the contract as a non-empty string.
    [Fact]
    public void NoSuccessfulAnswerIsNull()
    {
        var successfulButNull = _panel.ArmB
            .Concat(_panel.ArmC)
            .Count(r => r.IsSuccess && r.Output is null);

        Assert.Equal(0, successfulButNull);
    }

    // ── Controls that the already working skill is preserved ────────────────────
    // The eight answerable queries of arm B give the learned right sides.
    [Fact]
    public void TrainedAnswers_EightOfEight()
    {
        // Only those queries are taken whose formulas really were in the lessons.
        var answerable = _panel.ArmB.Where(r => r.Kind != "unknown").ToList();

        Assert.Equal(8, answerable.Count);

        for (int i = 0; i < answerable.Count; i++)
        {
            var row = answerable[i];

            Assert.True(row.IsSuccess, $"Выученная формула '{row.Query}' не ответила.");
            Assert.Equal(ExpressionMemoryPanel.ExpectedTrueAnswers[i], row.Output);
            Assert.Equal(1.0, row.Confidence);
            Assert.Equal(0, row.WarningsCount);
        }
    }

    // The shifted lessons change all eight answers: so the answer is taken from
    // the learned memory, not from an unchanging formula inside the code.
    [Fact]
    public void ShiftedLessons_ChangeEveryAnswer()
    {
        var trueArm    = _panel.ArmB.Where(r => r.Kind != "unknown").ToList();
        var shiftedArm = _panel.ArmC.Where(r => r.Kind != "unknown").ToList();

        // The same answer to one and the same query counts as a match.
        int agreements = trueArm
            .Zip(shiftedArm, (b, c) => b.Output == c.Output)
            .Count(same => same);

        Assert.Equal(0, agreements);
    }
}
