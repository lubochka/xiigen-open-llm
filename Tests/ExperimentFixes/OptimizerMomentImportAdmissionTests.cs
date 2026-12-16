// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using TensorCore.Core;
using TensorCore.Layers;
using TrainingLoop.Optimizers;
using Xunit;

namespace LlmFromScratch.Tests.ExperimentFixes;

// Acceptance of a narrow numeric repair of the portable state of the AdamW optimizer
// (Adaptive Moment estimation with Weight decay: an adaptive estimate of the moments with
// a separate decay of the weights). The owner's finding: formerly the code compared only
// names, lengths and the form of the record, while it copied the numbers themselves into a live optimizer.
//
// WHAT THIS CHECK DOES, in one phrase: it shows that an unfit number in
// the accumulated gradient estimates is rejected BOTH when a set of bytes is read from
// disk AND when it is transferred into a live optimizer, and the refusal names the record key,
// the place of the coordinate and the value itself, while the former live state after the refusal
// stays the same.
//
// Why this is important numerically: the update step divides the weight correction by the root of
// the second moment. The second moment stores the mean square of the gradient and so
// cannot be negative; a negative value gives the root of
// a negative number, that is, NaN (Not a Number), and this "not
// a number" then silently spreads over all the weights at each next step.
// A non-finite value in either of the two moments gives the same outcome.
//
// WHAT THIS CHECK DOES NOT DO, just as directly: it does NOT measure the quality of training,
// does NOT prove the retention of a previously learned answer and does NOT lift the resource pause
// of the general transfer of continued supervised training. The student's error on
// the exam input from the October observation is not reproduced here and
// is not supposed to be: it says nothing about this refusal.
public sealed class OptimizerMomentImportAdmissionTests
{
    // One optimizer step on a parameter so that it gets accumulated
    // gradient estimates and a non-zero step counter.
    private static void RunOneStep(AdamW optimizer, IReadOnlyList<Parameter> parameters)
    {
        foreach (var parameter in parameters)
        {
            // The gradient is set explicitly: training is not measured here.
            var gradient = new Tensor(parameter.Value.Shape);
            for (var index = 0; index < gradient.Data.Length; index++)
                gradient.Data[index] = 0.25f + (index * 0.125f);
            parameter.Value.Grad = gradient;
        }

        // A step with an explicit learning rate from the calling side.
        optimizer.Step(parameters, 0.001f);
    }

    // A parameter of a known length with known values.
    private static Parameter CreateParameter(int length, float seedValue)
    {
        var tensor = new Tensor(new TensorShape(length));
        for (var index = 0; index < length; index++)
            tensor.Data[index] = seedValue + index;
        return new Parameter(tensor);
    }

    // A live optimizer with one trained parameter and its name binding.
    private static (AdamW Optimizer, Parameter Parameter, AdamWParameterBinding[] Bindings)
        TrainedOptimizer()
    {
        // A parameter of three coordinates: the last coordinate is the one that will be corrupted.
        var parameter = CreateParameter(3, 1f);
        // The binding of the parameter's stable name to an object of the current process.
        var bindings = new[] { new AdamWParameterBinding("layer.0.weight", parameter) };
        // The optimizer makes one real step so that the moments become non-zero.
        var optimizer = new AdamW();
        RunOneStep(optimizer, new[] { parameter });
        return (optimizer, parameter, bindings);
    }

    // A copy of the exported state in which one number is replaced in the last coordinate
    // of the last record. The form and the lengths stay right,
    // so the refusal can come only from the numeric check.
    private static AdamWPortableState WithReplacedMoment(
        AdamWPortableState source,
        bool replaceSecondMoment,
        float replacement)
    {
        // The records of the state in order: only the last one changes.
        var entries = source.Entries.ToArray();
        // The last record is exactly the case that the owner named.
        var last = entries[^1];
        // Copies of both moments, so that the original state does not change.
        var firstMoment = last.FirstMoment.ToArray();
        var secondMoment = last.SecondMoment.ToArray();
        // The place of the substitution: the last coordinate of the record.
        var coordinate = secondMoment.Length - 1;
        if (replaceSecondMoment)
            secondMoment[coordinate] = replacement;
        else
            firstMoment[coordinate] = replacement;

        // The corrupted record is assembled by the historical constructor: it does not check
        // the numbers, and that is exactly why both consuming boundaries must refuse.
        entries[^1] = new AdamWPortableParameterState(
            last.Key, last.Dimensions.ToArray(), firstMoment, secondMoment);
        return new AdamWPortableState(source.FormatVersion, source.Step, entries);
    }

    [Theory]
    // A negative second moment: the owner's example is minus one.
    [InlineData(true, -1f, "равен -1")]
    // A non-finite second moment: "not a number" in the same coordinate.
    [InlineData(true, float.NaN, "не число")]
    // A non-finite first moment: a negative sign is legitimate for the first moment, a non-finite value is not.
    [InlineData(false, float.NaN, "не число")]
    public void PoisonedMoment_IsRefusedOnDiskReadAndOnImport_LiveStateUnchanged(
        bool replaceSecondMoment,
        float replacement,
        string expectedMessagePart)
    {
        // A live optimizer with one trained parameter.
        var (optimizer, _, bindings) = TrainedOptimizer();
        // The legitimate exported state is the base for corrupting one number.
        var legal = optimizer.ExportPortableState(bindings);
        // The former live state in bytes: it is what the absence of a change is checked against.
        var liveStateBefore = legal.ToBytes();
        // The former step number of the live optimizer.
        var liveStepBefore = legal.Step;
        // A corrupted copy of the same form and the same length.
        var poisoned = WithReplacedMoment(legal, replaceSecondMoment, replacement);
        // The set of bytes of the corrupted copy: this is the "reading from disk".
        var poisonedBytes = poisoned.ToBytes();

        // The first boundary: reading a set of bytes refuses with a named code.
        var read = AdamWPortableState.Read(poisonedBytes);
        Assert.False(read.IsSuccess);
        Assert.Equal(
            AdamWPortableParameterState.MomentValueInvalidCode, read.ErrorCode);
        Assert.Contains("layer.0.weight", read.ErrorMessage);
        Assert.Contains("координате 2", read.ErrorMessage);
        Assert.Contains(expectedMessagePart, read.ErrorMessage);
        // The former reading contract is kept: a refusal returns an empty reference.
        Assert.Null(AdamWPortableState.FromBytes(poisonedBytes));

        // The second boundary: the transfer into a live optimizer refuses with the same code.
        var imported = optimizer.ImportPortableState(bindings, poisoned);
        Assert.False(imported.IsSuccess);
        Assert.Equal(
            AdamWPortableParameterState.MomentValueInvalidCode, imported.ErrorCode);
        Assert.Contains("layer.0.weight", imported.ErrorMessage);
        Assert.Contains("координате 2", imported.ErrorMessage);
        Assert.Contains(expectedMessagePart, imported.ErrorMessage);
        // The former import contract is kept: a refusal returns the value "false".
        Assert.False(optimizer.TryImportPortableState(bindings, poisoned));

        // The live state after the refusal is exactly the same: the step and all the numbers of the moments.
        var liveStateAfter = optimizer.ExportPortableState(bindings);
        Assert.Equal(liveStepBefore, liveStateAfter.Step);
        Assert.Equal(liveStateBefore, liveStateAfter.ToBytes());

        // The third boundary: the checking factory of a record refuses too, that is,
        // an unfit record is not created by the product path at all.
        var created = AdamWPortableParameterState.Create(
            "layer.0.weight",
            [3],
            replaceSecondMoment ? [0.1f, 0.2f, 0.3f] : [0.1f, 0.2f, replacement],
            replaceSecondMoment ? [0.1f, 0.2f, replacement] : [0.1f, 0.2f, 0.3f]);
        Assert.False(created.IsSuccess);
        Assert.Equal(
            AdamWPortableParameterState.MomentValueInvalidCode, created.ErrorCode);
        Assert.Contains("координате 2", created.ErrorMessage);
    }

    [Fact]
    public void LegalNegativeFirstMomentAndZeroSecondMoment_StillLoadWithSameStepAndValues()
    {
        // A negative first moment is legitimate: it is an accumulated gradient.
        float[] firstMoment = [-0.5f, 0f, -2.25f];
        // A zero second moment is legitimate: the mean square of a gradient can be zero.
        float[] secondMoment = [0f, 1.5f, 0f];
        // The step number of a legitimate state.
        const int savedStep = 7;

        // The checking factory must admit such a state.
        var created = AdamWPortableParameterState.Create(
            "layer.0.weight", [3], firstMoment, secondMoment);
        Assert.True(created.IsSuccess);

        // The legitimate state as a set of bytes, as on disk.
        var saved = new AdamWPortableState(
            AdamWPortableState.CurrentFormatVersion, savedStep, [created.Value!]);
        var savedBytes = saved.ToBytes();

        // The first boundary: reading from disk admits it and returns the same numbers.
        var read = AdamWPortableState.Read(savedBytes);
        Assert.True(read.IsSuccess);
        Assert.Equal(savedStep, read.Value!.Step);
        Assert.Equal(firstMoment, read.Value!.Entries[0].FirstMoment);
        Assert.Equal(secondMoment, read.Value!.Entries[0].SecondMoment);

        // The second boundary: the transfer into a newly opened optimizer is admitted.
        var parameter = CreateParameter(3, 1f);
        var bindings = new[] { new AdamWParameterBinding("layer.0.weight", parameter) };
        var restarted = new AdamW();
        var imported = restarted.ImportPortableState(bindings, read.Value!);
        Assert.True(imported.IsSuccess);
        // Exactly one record is transferred.
        Assert.Equal(1, imported.Value);

        // The same step number and the same values of the moments after the transfer.
        var reexported = restarted.ExportPortableState(bindings);
        Assert.Equal(savedStep, reexported.Step);
        Assert.Equal(firstMoment, reexported.Entries[0].FirstMoment);
        Assert.Equal(secondMoment, reexported.Entries[0].SecondMoment);
        Assert.Equal(savedBytes, reexported.ToBytes());
    }

    [Fact]
    public void FreshEmptyAndSparseStates_AreStillAdmitted()
    {
        // A legitimate empty state: a fresh optimizer without accumulated estimates.
        var fresh = new AdamWPortableState(
            AdamWPortableState.CurrentFormatVersion, 0, []);
        var parameter = CreateParameter(3, 1f);
        var bindings = new[] { new AdamWParameterBinding("layer.0.weight", parameter) };
        // An empty state is admitted: it is a legitimate variant of the start of training.
        var importedFresh = new AdamW().ImportPortableState(bindings, fresh);
        Assert.True(importedFresh.IsSuccess);
        Assert.Equal(0, importedFresh.Value);

        // A sparse state: bindings for two parameters, a record for only one.
        var second = CreateParameter(2, 9f);
        var sparseBindings = new[]
        {
            new AdamWParameterBinding("layer.0.weight", parameter),
            new AdamWParameterBinding("layer.1.bias", second),
        };
        var optimizer = new AdamW();
        RunOneStep(optimizer, new[] { parameter });
        // The export skips a parameter without an accumulated state.
        var sparse = optimizer.ExportPortableState(sparseBindings);
        Assert.Single(sparse.Entries);
        // A sparse state is admitted into a newly opened optimizer too.
        var importedSparse = new AdamW().ImportPortableState(sparseBindings, sparse);
        Assert.True(importedSparse.IsSuccess);
        Assert.Equal(1, importedSparse.Value);
    }
}
