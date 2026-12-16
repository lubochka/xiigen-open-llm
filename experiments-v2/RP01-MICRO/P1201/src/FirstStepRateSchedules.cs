// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Two EXPLICIT learning rate schedules are the only difference of the arms.
//
// Arm A: the present product schedule without any changes.
//          The warm-up is 4, the total 8, the top .001, the bottom .0001; at step 0 it gives
//          exactly 0 because the product formula of the warm-up equals
//          top * step / warm-up.
//
// Arm B: the very same schedule, but exactly at THE ZEROTH step a number
//          chosen in advance, top/4 = .00025, is taken instead of zero. Beginning with step 1
//          the product schedule works again: .00025, .0005, .00075.
//
// Both schedules are built of the real product class CosineWithWarmup:
// there is no rewritten copy of its formula in the experiment.

using TrainingLoop; // The product supervised training step is taken from here.
using TrainingLoop.Schedulers; // The product rate schedule is taken from here.

namespace P1201Experiment;

/// <summary>The description and the installation of the two explicit schedules of the first step.</summary>
internal static class FirstStepRateSchedules
{
    /// <summary>The present product schedule: this is what arm A receives.</summary>
    public static CosineWithWarmup Product(int warmupSteps, int totalSteps, float maxLr, float minLr)
        => new(warmupSteps, totalSteps, maxLr, minLr); // Exactly the numbers that the passport assigned.

    /// <summary>
    /// The schedule of arm B for the zeroth step: the same product class but
    /// set so that its value at step 0 equals top/4. The warm-up 0
    /// means that the formula goes at once by the cosine branch, and the equality
    /// of the upper and the lower rate makes its value constant and exact.
    /// </summary>
    public static CosineWithWarmup NonZeroFirstStep(int totalSteps, float maxLr)
    {
        var firstRate = maxLr / 4f; // The nonzero number of the first step chosen in advance.
        return new CosineWithWarmup(0, totalSteps, firstRate, firstRate); // The value at step 0 equals exactly firstRate.
    }

    /// <summary>What exactly every arm will give at each of the four steps, without calling the product from inside.</summary>
    public static double[] PlannedRates(string arm, int warmupSteps, int totalSteps, float maxLr, float minLr, int steps)
    {
        var product = Product(warmupSteps, totalSteps, maxLr, minLr); // The product schedule for reference.
        var rates = new double[steps]; // The numbers by steps.
        for (var step = 0; step < steps; step++)
            rates[step] = step == 0 && arm == "B"
                ? NonZeroFirstStep(totalSteps, maxLr).GetLr(0) // Arm B at the zeroth step.
                : product.GetLr(step); // In all other cases it is the product number.
        return rates; // The ready list of rates by steps.
    }

    /// <summary>
    /// Puts the schedule of arm B for exactly one call of a training step and
    /// returns a reminder by which this schedule is then taken off again.
    /// The replacement lives only inside the zeroth step: the product prohibition
    /// of a non-positive rate is not touched at that.
    /// </summary>
    public static CosineWithWarmup InstallForOneStep(Trainer trainer, CosineWithWarmup overrideSchedule)
    {
        var previous = NativeAccess.CurrentSchedule(trainer); // The product schedule is remembered completely.
        NativeAccess.InstallSchedule(trainer, overrideSchedule); // For the time of the step the schedule of arm B stands.
        return previous; // A reminder for returning the product schedule.
    }

    /// <summary>Returns the product schedule to its place right after the zeroth step.</summary>
    public static void Restore(Trainer trainer, CosineWithWarmup productSchedule)
        => NativeAccess.InstallSchedule(trainer, productSchedule); // From here on only the product schedule works.
}
