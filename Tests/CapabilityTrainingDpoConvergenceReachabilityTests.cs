// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using AgentInfrastructure.Logical;

namespace LlmFromScratch.Tests;

// Checks the second live consumer of the convergence monitor: the preference training
// loop (Direct Preference Optimization) in the capability training
// project. There are two different diseases there, not one: unreachability with a short
// step budget and the impossibility of stopping with a zero threshold. Both predicates
// are computed from the configuration and do not depend on each other. The numbers are derived from
// the actual behaviour of the monitor and from the live contract of the step budget, not from
// the memory of the test's author.
public class CapabilityTrainingDpoConvergenceReachabilityTests
{
    // Collects the diagnostic warnings so that the predicate can be checked
    // without starting a training run.
    private sealed class CapturingTraceListener : TraceListener
    {
        // The collected warning lines of this run.
        internal List<string> Captured { get; } = new();

        // Trace.TraceWarning arrives here as one finished message.
        public override void WriteLine(string? message)
        {
            // Empty lines of the log format carry no meaning for the check.
            if (!string.IsNullOrEmpty(message))
                Captured.Add(message);
        }

        // A partial write is of no interest to us: the predicate is emitted as a whole line.
        public override void Write(string? message)
        {
        }
    }

    // Reproduces exactly the current product training loop of this unit:
    // the monitor is not created with a zero threshold, the question of convergence is asked
    // only at steps that are multiples of the observation interval, and only when the monitor
    // exists. The order of the checks is the same as in the product.
    private static int SimulateTrainingLoop(
        int stepBudget,
        int windowSteps,
        float threshold,
        float flatLoss)
    {
        // The monitor is created the same way as in the training loop after the repair.
        var monitor = threshold == 0f
            ? null
            : new DefaultLogicalCapabilityTrainer.ConvergenceMonitor(
                threshold,
                windowSteps);
        // How many steps the loop actually executed before it exited.
        var executed = 0;
        for (var step = 1; step <= stepBudget; step++)
        {
            // Each step counts as executed before the convergence check.
            executed = step;
            // The same triple check in the same order as in the product.
            if (step % windowSteps == 0 &&
                monitor is not null &&
                monitor.ShouldStop(flatLoss))
            {
                break;
            }
        }

        return executed;
    }

    // Reproduces the former product loop before the repair: the monitor was
    // always created, including with a zero threshold, and it was always asked. It is needed
    // precisely to prove the observable neutrality of the repair.
    private static int SimulateTrainingLoopBeforeRepair(
        int stepBudget,
        int windowSteps,
        float threshold,
        float flatLoss)
    {
        // The former unconditional creation of the monitor.
        var monitor = new DefaultLogicalCapabilityTrainer.ConvergenceMonitor(
            threshold,
            windowSteps);
        // How many steps the former loop executed.
        var executed = 0;
        for (var step = 1; step <= stepBudget; step++)
        {
            // A step counts as executed before the check, as it did earlier.
            executed = step;
            // The former condition without a check that the monitor exists.
            if (step % windowSteps == 0 && monitor.ShouldStop(flatLoss))
                break;
        }

        return executed;
    }

    [Fact]
    public void Wrapper_CannotReportStopBeforeThirdObservation()
    {
        // A completely constant loss is the most favourable case for
        // stopping. If the thin wrapper cannot answer "it is time" even here,
        // then before the third observation it cannot answer so at all.
        var monitor = new DefaultLogicalCapabilityTrainer.ConvergenceMonitor(
            threshold: 0.01f,
            windowSteps: 1);

        // The first observation only remembers the initial loss.
        Assert.False(monitor.ShouldStop(0.5f));
        // The second observation gives only one stable comparison.
        Assert.False(monitor.ShouldStop(0.5f));
        // Only the third observation gives two stable comparisons in a row.
        Assert.True(monitor.ShouldStop(0.5f));
    }

    [Fact]
    public void Wrapper_AtZeroThresholdNeverReportsStopEvenForIdenticalLosses()
    {
        // Zero threshold: the comparison "the change is less than zero" is false even with
        // completely equal losses, because zero is never less than zero.
        var monitor = new DefaultLogicalCapabilityTrainer.ConvergenceMonitor(
            threshold: 0f,
            windowSteps: 1);

        // Twenty identical observations in a row, and not a single "it is time".
        for (var observation = 1; observation <= 20; observation++)
            Assert.False(monitor.ShouldStop(0.5f));
    }

    [Fact]
    public void Wrapper_AtNegativeZeroThresholdIsEquallyDead()
    {
        // Negative zero passes the configuration check because "less than
        // zero" is false for it, and inside the monitor it equals zero.
        var monitor = new DefaultLogicalCapabilityTrainer.ConvergenceMonitor(
            threshold: -0f,
            windowSteps: 1);

        // The behaviour is exactly the same as with ordinary zero: stopping is impossible.
        for (var observation = 1; observation <= 10; observation++)
            Assert.False(monitor.ShouldStop(0.5f));
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 1)]
    [InlineData(3, 1)]
    [InlineData(1, 2)]
    [InlineData(5, 2)]
    [InlineData(5, 3)]
    [InlineData(5, 5)]
    [InlineData(1, 25)]
    [InlineData(5, 25)]
    public void TrainingLoop_NeverShortensRunWithinThreeObservationIntervals(
        int stepBudget,
        int windowSteps)
    {
        // The loss does not change at all, so convergence is obvious to a human.
        var executed = SimulateTrainingLoop(
            stepBudget,
            windowSteps,
            threshold: 0.01f,
            flatLoss: 0.5f);

        // The loop still runs to the end of the budget: there is nothing to cut it short with.
        Assert.Equal(stepBudget, executed);
    }

    [Theory]
    [InlineData(4, 1)]
    [InlineData(5, 1)]
    public void TrainingLoop_ShortensRunOnlyAboveThreeObservationIntervals(
        int stepBudget,
        int windowSteps)
    {
        // The same constant loss with a budget greater than three intervals.
        var executed = SimulateTrainingLoop(
            stepBudget,
            windowSteps,
            threshold: 0.01f,
            flatLoss: 0.5f);

        // The exit comes exactly at the third observation and saves steps.
        Assert.Equal(3 * windowSteps, executed);
        Assert.True(executed < stepBudget);
    }

    [Fact]
    public void TrainingLoop_ExactlyTwoAllowedConfigurationsCanEverShortenTheRun()
    {
        // The step budget of this unit is strictly limited by the live contract.
        var minimumBudget = LogicalDpoTrainingUnit.MinimumSupportedMaxStepCount;
        var maximumBudget = LogicalDpoTrainingUnit.MaximumSupportedMaxStepCount;
        // We take the intervals with a large margin around the default value of 25.
        const int maximumInterval = 30;
        // All the configurations that really shortened the run will land here.
        var shortening = new List<(int Budget, int Interval)>();
        for (var budget = minimumBudget; budget <= maximumBudget; budget++)
        {
            for (var interval = 1; interval <= maximumInterval; interval++)
            {
                // The case most favourable to stopping: a flat loss.
                var executed = SimulateTrainingLoop(
                    budget,
                    interval,
                    threshold: 0.002f,
                    flatLoss: 0.5f);
                // We count only an actual saving of steps as shortening.
                if (executed < budget)
                    shortening.Add((budget, interval));
            }
        }

        // The whole list is exhausted by two configurations, and both have interval 1.
        Assert.Equal(
            new[] { (4, 1), (5, 1) },
            shortening.OrderBy(row => row.Budget).ToArray());
        // A separate assertion by requirement: an interval of 2 or more is dead
        // under any permissible budget of this unit.
        Assert.DoesNotContain(shortening, row => row.Interval >= 2);
    }

    [Fact]
    public void UnreachabilityPredicate_AgreesWithSimulatedLoopOverWholeAllowedSpace()
    {
        // We take the budget limits from the live contract of the unit.
        var minimumBudget = LogicalDpoTrainingUnit.MinimumSupportedMaxStepCount;
        var maximumBudget = LogicalDpoTrainingUnit.MaximumSupportedMaxStepCount;
        // Intervals with a margin, including the default value of the request record.
        const int maximumInterval = 30;
        // How many pairs of settings were actually compared.
        var comparedRows = 0;
        for (var budget = minimumBudget; budget <= maximumBudget; budget++)
        {
            for (var interval = 1; interval <= maximumInterval; interval++)
            {
                // The observed behaviour: the run was not shortened by a single step.
                var executed = SimulateTrainingLoop(
                    budget,
                    interval,
                    threshold: 0.002f,
                    flatLoss: 0.5f);
                var loopNeverShortenedTheRun = executed == budget;
                // The predicate must agree with this observed behaviour.
                Assert.Equal(
                    loopNeverShortenedTheRun,
                    LogicalDpoTrainingUnit.ConvergenceDetectionIsUnreachable(
                        budget,
                        interval,
                        convergenceThreshold: 0.002f));
                comparedRows++;
            }
        }

        // The comparison really covered the whole permissible space.
        Assert.Equal((maximumBudget - minimumBudget + 1) * maximumInterval, comparedRows);
    }

    [Fact]
    public void ZeroThreshold_RepairIsObservationallyNeutralOverWholeAllowedSpace()
    {
        // The budget limits are the same live constants of the contract.
        var minimumBudget = LogicalDpoTrainingUnit.MinimumSupportedMaxStepCount;
        var maximumBudget = LogicalDpoTrainingUnit.MaximumSupportedMaxStepCount;
        const int maximumInterval = 30;
        for (var budget = minimumBudget; budget <= maximumBudget; budget++)
        {
            for (var interval = 1; interval <= maximumInterval; interval++)
            {
                // The former loop always created the monitor and always asked it.
                var before = SimulateTrainingLoopBeforeRepair(
                    budget,
                    interval,
                    threshold: 0f,
                    flatLoss: 0.5f);
                // The current loop does not create the monitor with a zero threshold.
                var after = SimulateTrainingLoop(
                    budget,
                    interval,
                    threshold: 0f,
                    flatLoss: 0.5f);
                // The number of executed steps is the same: the repair changes nothing.
                Assert.Equal(before, after);
                // And in both cases the run reaches the end of the budget.
                Assert.Equal(budget, after);
            }
        }
    }

    [Fact]
    public void TwoSignsAreIndependent_ZeroThresholdIsNeverReportedAsUnreachability()
    {
        // A configuration that would be unreachable without the zero.
        Assert.False(
            LogicalDpoTrainingUnit.ConvergenceDetectionIsUnreachable(
                maxStepCount: 1,
                convergenceWindowSteps: 25,
                convergenceThreshold: 0f));
        // And a configuration that would be perfectly reachable without the zero.
        Assert.False(
            LogicalDpoTrainingUnit.ConvergenceDetectionIsUnreachable(
                maxStepCount: 5,
                convergenceWindowSteps: 1,
                convergenceThreshold: 0f));
        // Both belong to the zero predicate, not to the unreachability predicate.
        Assert.True(
            LogicalDpoTrainingUnit
                .ConvergenceDetectionIsDisabledByZeroThreshold(0f));
        // Negative zero is the same case under the number comparison standard.
        Assert.True(
            LogicalDpoTrainingUnit
                .ConvergenceDetectionIsDisabledByZeroThreshold(-0f));
        // No working threshold is treated as zero by the predicate.
        Assert.False(
            LogicalDpoTrainingUnit
                .ConvergenceDetectionIsDisabledByZeroThreshold(0.002f));
    }

    [Fact]
    public void UnreachabilityPredicate_DoesNotDependOnMonitorExistence()
    {
        // The predicate must be a pure function of the configuration; otherwise, once the monitor
        // is no longer created, it would silently disappear together with it. We check this from the
        // signature itself: neither the monitor nor its type is among the parameters.
        var predicate = typeof(LogicalDpoTrainingUnit).GetMethod(
            nameof(LogicalDpoTrainingUnit.ConvergenceDetectionIsUnreachable),
            BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        Assert.NotNull(predicate);
        // All the parameters are only numbers of the configuration.
        Assert.Equal(
            new[] { typeof(int), typeof(int), typeof(float) },
            predicate!.GetParameters().Select(parameter => parameter.ParameterType).ToArray());
    }

    [Fact]
    public void RecordOwnDefaultConfigurationIsAlreadyUnreachable()
    {
        // We read the default values from the live request record, not from memory.
        var primaryConstructor = typeof(LogicalDpoTrainingRequest)
            .GetConstructors()
            .Single();
        var parameters = primaryConstructor.GetParameters();
        var defaultBudget = (int)parameters
            .Single(parameter => parameter.Name == "MaxStepCount")
            .DefaultValue!;
        var defaultInterval = (int)parameters
            .Single(parameter => parameter.Name == "ConvergenceWindowSteps")
            .DefaultValue!;
        var defaultThreshold = (float)parameters
            .Single(parameter => parameter.Name == "ConvergenceThreshold")
            .DefaultValue!;

        // The default threshold is a working one, so this is not the zero threshold case.
        Assert.False(
            LogicalDpoTrainingUnit
                .ConvergenceDetectionIsDisabledByZeroThreshold(defaultThreshold));
        // And the default configuration itself is already unreachable.
        Assert.True(
            LogicalDpoTrainingUnit.ConvergenceDetectionIsUnreachable(
                defaultBudget,
                defaultInterval,
                defaultThreshold));
        // And the loop with these values really goes through the whole budget.
        Assert.Equal(
            defaultBudget,
            SimulateTrainingLoop(
                defaultBudget,
                defaultInterval,
                defaultThreshold,
                flatLoss: 0.5f));
    }

    [Fact]
    public void ZeroThresholdConfiguration_EmitsOnlyTheZeroWarning()
    {
        // A rare budget, so that neighbouring tests cannot produce the same trace.
        const int stepBudget = 4447;
        var listener = new CapturingTraceListener();
        Trace.Listeners.Add(listener);
        try
        {
            // The same call that the product loop makes before the first step.
            LogicalDpoTrainingUnit.TraceConvergenceDetectionDiagnostics(
                stepBudget,
                convergenceWindowSteps: 25,
                convergenceThreshold: 0f);
            Trace.Flush();
        }
        finally
        {
            Trace.Listeners.Remove(listener);
        }

        // Exactly one trace of ours.
        var ours = listener.Captured
            .Where(message => message.Contains(
                stepBudget.ToString(CultureInfo.InvariantCulture),
                StringComparison.Ordinal))
            .ToArray();
        Assert.Single(ours);
        // This is precisely the zero threshold warning.
        Assert.Contains("disabled by a zero threshold", ours[0], StringComparison.Ordinal);
        // And it makes no noise about unreachability for the same configuration.
        Assert.DoesNotContain("unreachable", ours[0], StringComparison.Ordinal);
    }

    [Fact]
    public void UnreachableConfiguration_EmitsOnlyTheUnreachabilityWarningWithTheHardCap()
    {
        // A rare interval, so that the trace cannot be confused with a neighbouring test.
        const int stepBudget = 7;
        const int windowSteps = 8887;
        var listener = new CapturingTraceListener();
        Trace.Listeners.Add(listener);
        try
        {
            // A working threshold: the unreachability predicate is the one that must speak.
            LogicalDpoTrainingUnit.TraceConvergenceDetectionDiagnostics(
                stepBudget,
                windowSteps,
                convergenceThreshold: 0.002f);
            Trace.Flush();
        }
        finally
        {
            Trace.Listeners.Remove(listener);
        }

        // Exactly one trace of ours.
        var ours = listener.Captured
            .Where(message => message.Contains(
                windowSteps.ToString(CultureInfo.InvariantCulture),
                StringComparison.Ordinal))
            .ToArray();
        Assert.Single(ours);
        // Both numbers of the configuration are visible in the trace.
        Assert.Contains(
            stepBudget.ToString(CultureInfo.InvariantCulture),
            ours[0]);
        Assert.Contains("unreachable", ours[0], StringComparison.Ordinal);
        // And the hard ceiling of the budget, from which it follows that an
        // interval of 2 or more is fatal for this unit.
        Assert.Contains(
            "capped at " +
            LogicalDpoTrainingUnit.MaximumSupportedMaxStepCount
                .ToString(CultureInfo.InvariantCulture) +
            " steps",
            ours[0],
            StringComparison.Ordinal);
        // And it makes no noise about a zero threshold.
        Assert.DoesNotContain("zero threshold", ours[0], StringComparison.Ordinal);
    }

    [Fact]
    public void RealLiveCallerConfigurationWithDefaultIntervalIsReported()
    {
        // This is what two of the three live callers look like: they do not pass the interval
        // at all, so the default value of the record is taken, and the step budget
        // cannot exceed the hard ceiling of the unit.
        var stepBudget = LogicalDpoTrainingUnit.MaximumSupportedMaxStepCount;
        const int defaultInterval = 25;
        var listener = new CapturingTraceListener();
        Trace.Listeners.Add(listener);
        try
        {
            // The same call as in the product loop.
            LogicalDpoTrainingUnit.TraceConvergenceDetectionDiagnostics(
                stepBudget,
                defaultInterval,
                convergenceThreshold: 0.002f);
            Trace.Flush();
        }
        finally
        {
            Trace.Listeners.Remove(listener);
        }

        // This live configuration must get the unreachability warning.
        var ours = listener.Captured
            .Where(message =>
                message.Contains("unreachable", StringComparison.Ordinal) &&
                message.Contains(
                    "intervals of " +
                    defaultInterval.ToString(CultureInfo.InvariantCulture) +
                    " steps",
                    StringComparison.Ordinal))
            .ToArray();
        Assert.Single(ours);
    }

    [Fact]
    public void ReachableConfiguration_EmitsNoDiagnosticWarning()
    {
        // The only live reachable layout of this unit: interval 1 and
        // a budget strictly greater than three intervals.
        const int windowSteps = 1;
        var stepBudget = LogicalDpoTrainingUnit.MaximumSupportedMaxStepCount;
        var listener = new CapturingTraceListener();
        Trace.Listeners.Add(listener);
        try
        {
            // A reachable configuration must not get a false signal.
            LogicalDpoTrainingUnit.TraceConvergenceDetectionDiagnostics(
                stepBudget,
                windowSteps,
                convergenceThreshold: 0.002f);
            Trace.Flush();
        }
        finally
        {
            Trace.Listeners.Remove(listener);
        }

        // Not a single trace about convergence in this run.
        Assert.DoesNotContain(
            listener.Captured,
            message => message.Contains(
                "convergence detection",
                StringComparison.Ordinal));
    }
}
