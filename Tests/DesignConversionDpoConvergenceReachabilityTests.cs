// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using System.Diagnostics;
using System.Globalization;
using DesignConversionDomain;
using DPO;

namespace LlmFromScratch.Tests;

// Checks that the detection of DPO (Direct Preference Optimization) convergence
// is no longer switched off silently: a configuration with a step budget of less than three
// observation intervals gets a visible unreachability warning, while a reachable
// configuration does not get a false signal. The numbers in the tests are derived from
// the actual behaviour of the monitor, not from a constant in the code.
public class DesignConversionDpoConvergenceReachabilityTests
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

    // Reproduces exactly the condition of the bridge's product loop: the monitor is
    // asked only at steps that are multiples of the observation interval.
    private static int SimulateBridgeLoop(
        int stepBudget,
        int windowSteps,
        float threshold,
        float flatLoss)
    {
        // The monitor is created the same way as in ExecuteDpoStepLoop.
        var monitor = threshold == 0f
            ? null
            : new DpoConvergenceMonitor(threshold, windowSteps);
        // How many steps the loop actually executed before it exited.
        var executed = 0;
        for (var step = 1; step <= stepBudget; step++)
        {
            // Each step counts as executed before the convergence check.
            executed = step;
            // The same triple check as in the product loop.
            if (monitor is not null &&
                step % windowSteps == 0 &&
                monitor.ShouldStop(flatLoss))
            {
                break;
            }
        }

        return executed;
    }

    [Fact]
    public void Monitor_CannotReportStopBeforeThirdObservation()
    {
        // A completely constant loss is the most favourable case for
        // stopping: if the monitor cannot answer "it is time" even here, then
        // it cannot answer "it is time" before the third observation at all.
        var monitor = new DpoConvergenceMonitor(threshold: 0.01f, windowSteps: 1);

        // The first observation only remembers the initial loss.
        Assert.False(monitor.ShouldStop(0.5f));
        // The second observation gives only one stable comparison.
        Assert.False(monitor.ShouldStop(0.5f));
        // Only the third observation gives two stable comparisons in a row.
        Assert.True(monitor.ShouldStop(0.5f));
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 1)]
    [InlineData(3, 1)]
    [InlineData(25, 25)]
    [InlineData(50, 25)]
    [InlineData(74, 25)]
    [InlineData(75, 25)]
    public void BridgeLoop_NeverShortensRunUpToThreeObservationIntervals(
        int stepBudget,
        int windowSteps)
    {
        // The loss does not change at all, so convergence is obvious to a human.
        var executed = SimulateBridgeLoop(
            stepBudget,
            windowSteps,
            threshold: 0.01f,
            flatLoss: 0.5f);

        // The loop still runs to the end of the budget: there is nothing to shorten the run with.
        Assert.Equal(stepBudget, executed);
    }

    [Theory]
    [InlineData(4, 1)]
    [InlineData(76, 25)]
    [InlineData(100, 25)]
    public void BridgeLoop_ShortensRunOnlyAboveThreeObservationIntervals(
        int stepBudget,
        int windowSteps)
    {
        // The same constant loss with a budget greater than three intervals.
        var executed = SimulateBridgeLoop(
            stepBudget,
            windowSteps,
            threshold: 0.01f,
            flatLoss: 0.5f);

        // The exit comes exactly at the third observation and really saves steps.
        Assert.Equal(3 * windowSteps, executed);
        Assert.True(executed < stepBudget);
    }

    [Fact]
    public void BridgeLoop_AtExactlyThreeIntervalsDetectsOnLastStepAndSavesNothing()
    {
        // Exactly three observation intervals with the default interval.
        const int windowSteps = 25;
        const int stepBudget = 3 * windowSteps;

        // The monitor that was asked three times does find convergence after all.
        var monitor = new DpoConvergenceMonitor(
            threshold: 0.01f,
            windowSteps: windowSteps);
        Assert.False(monitor.ShouldStop(0.5f));
        Assert.False(monitor.ShouldStop(0.5f));
        Assert.True(monitor.ShouldStop(0.5f));

        // But in the loop this third observation coincides with the last step of the budget,
        // so not a single step is saved; that is exactly why such a configuration
        // is also considered unreachable and gets a warning.
        Assert.Equal(
            stepBudget,
            SimulateBridgeLoop(
                stepBudget,
                windowSteps,
                threshold: 0.01f,
                flatLoss: 0.5f));
        Assert.True(
            DesignConversionDpoPolicyCheckpointBridge
                .ConvergenceDetectionIsUnreachable(
                    stepBudget,
                    windowSteps,
                    convergenceThreshold: 0.01f));
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 1)]
    [InlineData(3, 1)]
    [InlineData(4, 1)]
    [InlineData(24, 25)]
    [InlineData(25, 25)]
    [InlineData(50, 25)]
    [InlineData(74, 25)]
    [InlineData(75, 25)]
    [InlineData(100, 25)]
    public void UnreachabilityPredicate_AgreesWithSimulatedLoopBehaviour(
        int stepBudget,
        int windowSteps)
    {
        // The actual behaviour of the loop with a completely constant loss.
        var executed = SimulateBridgeLoop(
            stepBudget,
            windowSteps,
            threshold: 0.01f,
            flatLoss: 0.5f);
        // The run was not shortened even with a perfectly flat loss, so the check
        // decides nothing and the configuration is unreachable.
        var simulationNeverShortenedTheRun = executed == stepBudget;

        // The predicate must match the measured behaviour on every pair of numbers.
        Assert.Equal(
            simulationNeverShortenedTheRun,
            DesignConversionDpoPolicyCheckpointBridge
                .ConvergenceDetectionIsUnreachable(
                    stepBudget,
                    windowSteps,
                    convergenceThreshold: 0.01f));
    }

    [Fact]
    public void UnreachabilityPredicate_TreatsZeroThresholdAsIntentionalDisable()
    {
        // A threshold of 0 switches the check off deliberately: this is not a hidden defect.
        Assert.False(
            DesignConversionDpoPolicyCheckpointBridge
                .ConvergenceDetectionIsUnreachable(
                    dpoStepCount: 1,
                    convergenceWindowSteps: 25,
                    convergenceThreshold: 0f));
    }

    [Fact]
    public void UnreachabilityPredicate_SurvivesVeryLargeObservationInterval()
    {
        // The tripled interval must not overflow the integer and accidentally
        // turn an unreachable configuration into a reachable one.
        Assert.True(
            DesignConversionDpoPolicyCheckpointBridge
                .ConvergenceDetectionIsUnreachable(
                    dpoStepCount: int.MaxValue,
                    convergenceWindowSteps: int.MaxValue,
                    convergenceThreshold: 0.002f));
    }

    [Fact]
    public void UnreachableConfiguration_EmitsOneDiagnosticWarningWithBothNumbers()
    {
        // Rare numbers, so that neighbouring tests cannot produce the same trace.
        const int stepBudget = 7;
        const int windowSteps = 9991;
        var listener = new CapturingTraceListener();
        Trace.Listeners.Add(listener);
        try
        {
            // The same call that the product loop makes before the first step.
            DesignConversionDpoPolicyCheckpointBridge
                .TraceUnreachableConvergenceDetection(
                    stepBudget,
                    windowSteps,
                    convergenceThreshold: 0.002f);
            Trace.Flush();
        }
        finally
        {
            Trace.Listeners.Remove(listener);
        }

        // Exactly one trace with our observation interval.
        var ours = listener.Captured
            .Where(message => message.Contains(
                windowSteps.ToString(CultureInfo.InvariantCulture),
                StringComparison.Ordinal))
            .ToArray();
        Assert.Single(ours);
        // Both numbers from which unreachability follows are visible in the trace.
        Assert.Contains(
            stepBudget.ToString(CultureInfo.InvariantCulture),
            ours[0]);
        Assert.Contains("unreachable", ours[0], StringComparison.Ordinal);
    }

    [Fact]
    public void ReachableConfiguration_EmitsNoDiagnosticWarning()
    {
        // Rare numbers of a reachable configuration: three intervals are 993 steps, and the budget of
        // 1000 is strictly larger, so an exit at step 993 saves 7 steps.
        const int stepBudget = 1000;
        const int windowSteps = 331;
        var listener = new CapturingTraceListener();
        Trace.Listeners.Add(listener);
        try
        {
            // A reachable configuration must not get a false signal.
            DesignConversionDpoPolicyCheckpointBridge
                .TraceUnreachableConvergenceDetection(
                    stepBudget,
                    windowSteps,
                    convergenceThreshold: 0.002f);
            Trace.Flush();
        }
        finally
        {
            Trace.Listeners.Remove(listener);
        }

        // Not a single trace with our observation interval.
        Assert.DoesNotContain(
            listener.Captured,
            message => message.Contains(
                windowSteps.ToString(CultureInfo.InvariantCulture),
                StringComparison.Ordinal));
    }
}
