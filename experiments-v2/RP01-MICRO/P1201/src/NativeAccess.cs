// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// A narrow experimental adapter to the assigned closed members of the product.
// The mention of a member in the passport does not make it open, so the access is taken
// by reflection. The accessibility of the product does NOT change, the product sources are not
// edited, the product prohibition of a non-positive rate is not switched off.

using System.Reflection; // Needed for the access to the closed fields of the product.
using TrainingLoop; // The product supervised training step is taken from here.
using TrainingLoop.Schedulers; // The product rate schedule is taken from here.

namespace P1201Experiment;

/// <summary>The missing capability of the product is named exactly and is not hidden.</summary>
internal sealed class MissingNativeCapabilityException : Exception
{
    public MissingNativeCapabilityException(string type, string member, string detail)
        : base($"НЕДОСТУПЕН ЧЛЕН ПРОДУКТА: {type}.{member} — {detail}")
    {
        TypeName = type; // The type of the missing capability.
        MemberName = member; // The member of the missing capability.
        Detail = detail; // The explanation for the report.
    }

    public string TypeName { get; } // The type of the missing capability.
    public string MemberName { get; } // The member of the missing capability.
    public string Detail { get; } // The explanation for the report.
}

/// <summary>The adapter to the two closed places of the product training that this experiment needs.</summary>
internal static class NativeAccess
{
    private static readonly List<string> Reached = []; // The inventory of the actually touched members of the product.

    /// <summary>Which private members of the product the experiment really opened.</summary>
    public static IReadOnlyList<string> ReachedMembers => Reached;

    /// <summary>The closed field of the rate schedule inside the product Trainer.</summary>
    private static FieldInfo SchedulerField()
        => typeof(Trainer).GetField("_scheduler", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new MissingNativeCapabilityException(
                "TrainingLoop.Trainer", "_scheduler", "закрытое поле расписания скорости обучения не найдено");

    /// <summary>The closed counter of a supervised training step inside the product Trainer.</summary>
    private static FieldInfo SupervisedStepField()
        => typeof(Trainer).GetField("_supervisedStep", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new MissingNativeCapabilityException(
                "TrainingLoop.Trainer", "_supervisedStep", "закрытый счётчик шага обучения с учителем не найден");

    /// <summary>Which schedule stands now inside the training step.</summary>
    public static CosineWithWarmup CurrentSchedule(Trainer trainer)
    {
        var field = SchedulerField(); // The closed field of the schedule.
        Remember("TrainingLoop.Trainer._scheduler"); // The touched member is recorded in the inventory.
        return (CosineWithWarmup)field.GetValue(trainer)!; // The real product object of the schedule.
    }

    /// <summary>Puts the given schedule inside the training step (the only factor of arm B).</summary>
    public static void InstallSchedule(Trainer trainer, CosineWithWarmup schedule)
    {
        var field = SchedulerField(); // The closed field of the schedule.
        try
        {
            field.SetValue(trainer, schedule); // The training step begins to ask the passed schedule for the rate.
        }
        catch (Exception error) // A refusal of the environment is named exactly and not hidden behind "it did not work out".
        {
            throw new MissingNativeCapabilityException(
                "TrainingLoop.Trainer", "_scheduler", "запись закрытого поля расписания отклонена: " + error.Message);
        }

        if (!ReferenceEquals(field.GetValue(trainer), schedule)) // The replacement must take hold.
            throw new MissingNativeCapabilityException(
                "TrainingLoop.Trainer", "_scheduler", "подмена расписания не закрепилась");
        Remember("TrainingLoop.Trainer._scheduler"); // The touched member is recorded in the inventory.
    }

    /// <summary>How many supervised training steps the product has already counted for this Trainer.</summary>
    public static int SupervisedStep(Trainer trainer)
    {
        var field = SupervisedStepField(); // The closed step counter.
        Remember("TrainingLoop.Trainer._supervisedStep"); // The touched member is recorded in the inventory.
        return (int)field.GetValue(trainer)!; // The actual value of the counter, without a change.
    }

    /// <summary>Remembers a touched member once, so that the inventory does not swell with repeats.</summary>
    private static void Remember(string member)
    {
        if (!Reached.Contains(member))
            Reached.Add(member); // Each member is named in the inventory exactly once.
    }
}
