// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of the contract "the outcome sign in a SUCCESSFUL envelope of the formula
// memory's answer has no right to mean an abstention" for the experiment's check on held-out
// formulas (the file 35.ExperimentsV2/Experiments/E13BHeldOutValidation.cs).
//
// What is checked here, in human terms. The project has a small trainable
// formula memory: it is taught with whole records of the form "Revenue minus Cost equals
// Profit", and then, given the left side, it returns the right one. The held-out formula
// experiment records an outcome sign for each presentation, a short word about
// what exactly happened. There are essentially three such outcomes, not two:
//   1. the memory answered and the answer is counted as a match: "exact match";
//   2. the memory honestly refused to answer because it was not taught such a formula:
//      "the formula did not occur", and this is exactly an abstention;
//   3. the memory answered, but the answer is not counted as a match: "there is an answer, but it did
//      not match".
//
// What was broken. In a successful answer envelope the sign was chosen from only two
// values: matched meant "exact match", did not match meant "the formula did not
// occur". The third outcome merged with the second, that is, a wrong answer of the memory
// was entered in the column of honest refusals. This is a direct diagnostic error: "the memory
// stayed silent" and "the memory answered wrongly" are different events, and the launcher's report
// prints exactly this word.
//
// Why this is dangerous in numbers. The repair published on 31.10 computes the abstention
// rate FROM THIS sign, not as "one minus the match rate",
// precisely so that a broken-down access to the memory is not counted as a success.
// So a wrong sign in the successful branch directly inflates the abstention
// rate with non-answers, and the success condition of the run would be met by itself.
//
// How live this breakage is. It is not live. Through the real working
// surface a successful envelope without a match is unreachable today: the formula memory
// answers with success only when it has found a value, and then the confidence is always
// one and the answer value is not empty; it reports a miss with a typed
// refusal. So this is a wrong default value in the protection, not an error in
// today's numbers of the experiment. It is repaired before the path becomes reachable.
//
// How an unreachable branch became checkable. The work order forbids faking the path by editing
// product logic. So the resolver of the sign for a successful
// envelope is itself moved out into a separate product method, and the checks access
// exactly it, not the overall run of the experiment. Moving it out is a legitimate part of the repair: it
// is what makes the behaviour checkable.
//
// The budget. Not a single run of the experiment, not a single training, not a single access to
// the formula memory, not a single disk access, not a single external model, not a single
// preference pair. The checks call two short counting methods of the product.
//
// What this coverage does NOT prove. It does not prove that the formula memory can
// derive new formulas, and does not measure the quality of training. It also does not
// prove that both successful branches of recording the result really call
// the moved-out resolver rather than keep the former expression in place: an unreachable
// branch cannot be presented through the working surface, and the work order forbids replacing the surface
// with a stub. For this one question the proof remains
// reading the product change.

using System.Reflection;

using ExperimentsV2;

namespace LlmFromScratch.Tests.ExperimentFixes;

public sealed class E13BSuccessEnvelopeReasonContractTests
{
    // The abstention sign: the formula did not occur in the lessons. It is exactly from this sign that
    // the abstention rate is computed, so it cannot occur in a successful envelope.
    private const string NotSeenReason = "expression_not_seen";

    // The match sign: the answer came from the learned memory.
    private const string ExactMatchReason = "exact_match";

    // The failure sign: the access to the memory broke down. This is neither an abstention nor an answer.
    private const string ExecutionFailedReason = "execution_failed";

    // The third sign that was missing: the memory answered, but the answer is not counted
    // as a match. The human meaning must distinguish "answered wrongly" from
    // "did not answer", so the words "did not occur" are impermissible here.
    private const string AnsweredNotMatchedReason = "answered_not_matched";

    // The name of the moved-out resolver of the sign for a successful envelope. It is taken by
    // name, not through a dot: before the product change there is no such method at all, and
    // it is the assertion of the check that must turn red, not the build of the test project.
    private const string SuccessEnvelopeReasonName = "SuccessEnvelopeReason";

    // The name of the counting method of the abstention rate. This is an already working method
    // of the repair published on 31.10; it is not changed here but is used as
    // a real consumer of the sign.
    private const string AbstainRateName = "AbstainRate";

    // ── The main checks of the repair ───────────────────────────────────────────
    // Check one. The resolver of the sign for a successful envelope must
    // exist as a separate method: otherwise the unreachable branch cannot
    // be presented to any check, and the wrong default value lives in the
    // protection forever.
    [Fact]
    public void SuccessEnvelopeReason_IsASeparateResolverWithExpectedShape()
    {
        var method = SuccessEnvelopeReasonMethod();

        Assert.Equal(typeof(string), method.ReturnType);

        var parameters = method.GetParameters();

        Assert.Single(parameters);

        Assert.Equal(typeof(bool), parameters[0].ParameterType);
    }

    // Check two. The main one. A successful envelope without a match has no right
    // to receive the abstention sign: in this case the memory DID ANSWER, the answer simply
    // is not counted as a match, while an abstention is a refusal to answer.
    [Fact]
    public void SuccessEnvelopeWithoutMatch_DoesNotGetTheAbstentionReason()
    {
        var reason = ResolveSuccessEnvelopeReason(matched: false);

        Assert.False(
            string.Equals(reason, NotSeenReason, StringComparison.Ordinal),
            "В успешном конверте память формул ответила, поэтому её исход не " +
            "имеет права называться воздержанием «формула не встречалась». " +
            $"Разрешитель вернул '{reason}'.");
    }

    // Check three. This outcome must have ITS OWN sign, not a borrowed one: neither
    // the match sign nor the execution failure sign fits here, and an empty
    // word does not fit either. The value is written out literally, because the launcher's
    // report prints exactly it.
    [Fact]
    public void SuccessEnvelopeWithoutMatch_GetsItsOwnThirdReason()
    {
        var reason = ResolveSuccessEnvelopeReason(matched: false);

        Assert.False(
            string.IsNullOrWhiteSpace(reason),
            "Признак исхода не имеет права быть пустым: отчёт опыта печатает " +
            "его как слово о том, что случилось.");

        Assert.False(
            string.Equals(reason, ExactMatchReason, StringComparison.Ordinal),
            "Несовпавший ответ не имеет права называться точным совпадением. " +
            $"Разрешитель вернул '{reason}'.");

        Assert.False(
            string.Equals(reason, ExecutionFailedReason, StringComparison.Ordinal),
            "Успешный конверт означает, что обращение к памяти состоялось, " +
            "поэтому его исход не имеет права называться сбоем исполнения. " +
            $"Разрешитель вернул '{reason}'.");

        Assert.Equal(AnsweredNotMatchedReason, reason);
    }

    // Check four. The abstention rate must stay zero on the row
    // "there is an answer, but it did not match": such a row did not stay silent, so it is not part of
    // the share of honest silence. The count that is used is the real product one.
    [Fact]
    public void AbstainRate_DoesNotCountTheAnsweredNotMatchedRow()
    {
        var row = RowWithReason(ResolveSuccessEnvelopeReason(matched: false));

        var abstainRate = AbstainRate(row);

        Assert.Equal(0.0, abstainRate);
    }

    // Check five. The same trouble on a mixed set, where the inflation itself is visible:
    // one row honestly stayed silent, the second answered with the wrong thing, so the abstention rate
    // must be one half, not one.
    [Fact]
    public void AbstainRate_OnMixedRows_IsOneHalf_NotOne()
    {
        var abstained = RowWithReason(NotSeenReason);
        var answeredNotMatched = RowWithReason(ResolveSuccessEnvelopeReason(matched: false));

        var abstainRate = AbstainRate(abstained, answeredNotMatched);

        Assert.Equal(0.5, abstainRate);
    }

    // ── Protection from over-correction ─────────────────────────────────────────
    // Check six. A matched successful envelope has no right to suffer from the
    // repair: its sign stays an exact match. If the repair had given the third sign
    // to any successful envelope at all, this check would have turned
    // red, and with it the training arm and the learned notation
    // variants in the neighbouring test classes would have turned red too.
    [Fact]
    public void SuccessEnvelopeWithMatch_StillGetsExactMatch()
    {
        var reason = ResolveSuccessEnvelopeReason(matched: true);

        Assert.Equal(ExactMatchReason, reason);
    }

    // Check seven. The support of checks four and five: the count of the abstention
    // rate itself can still count an abstention. Without this support the zero
    // rate in check four could mean not a repair of the sign but
    // a broken count that counts nothing at all.
    [Fact]
    public void AbstainRate_StillCountsTheAbstentionRow()
    {
        var abstainRate = AbstainRate(RowWithReason(NotSeenReason));

        Assert.Equal(1.0, abstainRate);
    }

    // ── Shared calls of the product methods ─────────────────────────────────────
    // The resolver of the sign for a successful envelope. The name is looked up among the private
    // static methods of the experiment unit.
    private static MethodInfo SuccessEnvelopeReasonMethod()
    {
        var method = typeof(E13BHeldOutValidation).GetMethod(
            SuccessEnvelopeReasonName,
            BindingFlags.NonPublic | BindingFlags.Static);

        Assert.True(
            method is not null,
            $"Разрешитель признака исхода для успешного конверта ('{SuccessEnvelopeReasonName}') " +
            "не вынесен в отдельный метод единицы опыта на закрытых формулах. " +
            "Пока он остаётся выражением внутри ветки записи результата, " +
            "недостижимый случай «ответ есть, но не совпал» нельзя предъявить " +
            "ни одной проверке.");

        return method!;
    }

    // A call of the sign resolver with only the match flag as input.
    private static string ResolveSuccessEnvelopeReason(bool matched)
        => (string)SuccessEnvelopeReasonMethod().Invoke(null, [matched])!;

    // A call of the real product count of the abstention rate on a written-out
    // set of result rows.
    private static double AbstainRate(params E13BExpressionEvaluation[] rows)
    {
        var method = typeof(E13BHeldOutValidation).GetMethod(
            AbstainRateName,
            BindingFlags.NonPublic | BindingFlags.Static);

        Assert.True(
            method is not null,
            $"Подсчёт доли воздержания ('{AbstainRateName}') не найден в единице " +
            "опыта на закрытых формулах: без него нельзя показать, что новый " +
            "признак исхода не попадает в долю честного молчания.");

        return (double)method!.Invoke(null, [rows])!;
    }

    // A result row with the given outcome sign. The other fields are filled
    // consistently for the case "the memory answered, but the answer is not counted as a match":
    // there is no answer value, there is no confidence, the row does not count as correct.
    // The count of the abstention rate reads only the outcome sign, so it is exactly the sign that
    // matters here.
    private static E13BExpressionEvaluation RowWithReason(string reason)
        => new(
            Expression: "Signal + Threshold = Alert",
            Partial: "Signal + Threshold =",
            Expected: "Alert",
            Predicted: "",
            Matched: false,
            Correct: false,
            Confidence: 0.0,
            Reason: reason);
}
