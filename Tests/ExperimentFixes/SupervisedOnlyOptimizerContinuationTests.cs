// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using System.Text;
using ContinuousLearning;
using TensorCore.Core;
using TrainingLoop.Optimizers;
using Xunit;

namespace LlmFromScratch.Tests.ExperimentFixes;

// One small continued session on an already existing tiny model.
// After the moments appear, the state is saved, a new session reads the same
// step and the same values, while a fresh optimizer on the same weights does not have them.
// A negative second moment is rejected, and the former moments stay.
public sealed class SupervisedOnlyOptimizerContinuationTests
{
    [Fact]
    public void SavedSupervisedOnlyContinuation_RestoresStepAndMoments_AndRefusesNegativeSecondMoment()
    {
        // The same tiny fixture that the continuous learning sessions use.
        using var fixture = new TinyTrainingFixtureCL();
        // The factory opens a session from an immutable base checkpoint.
        var factory = fixture.CreateFactory();
        // The first session. There are no moments yet: the optimizer has just been created.
        var opened = factory.Create("BUG");
        Assert.True(opened.IsSuccess, opened.ErrorMessage);
        var source = opened.Value!;

        // One step over the parameters of the already loaded model, without a new training campaign.
        var parameters = source.Model.GetCheckpointParameterEntries()
            .Select(entry => entry.Parameter)
            .ToArray();
        foreach (var parameter in parameters)
        {
            var gradient = new Tensor(parameter.Value.Shape);
            for (var index = 0; index < gradient.Data.Length; index++)
                gradient.Data[index] = 0.25f;
            parameter.Value.Grad = gradient;
        }

        source.Optimizer.Step(parameters, 0.001f);

        // The save writes the portable AdamW state and the SupervisedOnly mark.
        var saved = source.SaveSupervisedOnlyContinuation();
        Assert.True(saved.IsSuccess, saved.ErrorMessage);
        Assert.Equal(
            SupervisedOnlyContinuationCheckpoint.SupervisedOnlyMode,
            saved.Value!.Mode);
        Assert.True(saved.Value.OptimizerState.Step > 0);
        Assert.NotEmpty(saved.Value.OptimizerState.Entries);

        // The bytes of the continuation contain both the mark and the optimizer state.
        var stored = saved.Value.ToBytes();
        Assert.True(stored.IsSuccess, stored.ErrorMessage);
        Assert.Contains(
            SupervisedOnlyContinuationCheckpoint.SupervisedOnlyMode,
            Encoding.UTF8.GetString(stored.Value!));

        // The next opening reads the same frame and not the first session's object in memory.
        var reread = SupervisedOnlyContinuationCheckpoint.Read(stored.Value);
        Assert.True(reread.IsSuccess, reread.ErrorMessage);
        Assert.Equal(
            SupervisedOnlyContinuationCheckpoint.SupervisedOnlyMode,
            reread.Value!.Mode);

        // The new session imports the saved state into its own new AdamW.
        var continued = factory.Create("BUG", reread.Value);
        Assert.True(continued.IsSuccess, continued.ErrorMessage);
        var continuedSession = continued.Value!;
        Assert.NotSame(source.Optimizer, continuedSession.Optimizer);
        Assert.NotSame(source.Model, continuedSession.Model);

        var continuedState = continuedSession.SaveSupervisedOnlyContinuation();
        Assert.True(continuedState.IsSuccess, continuedState.ErrorMessage);
        Assert.Equal(
            saved.Value.OptimizerState.Step,
            continuedState.Value!.OptimizerState.Step);
        Assert.Equal(
            saved.Value.OptimizerState.ToBytes(),
            continuedState.Value.OptimizerState.ToBytes());

        // A fresh optimizer on the same loaded weights does not have these values.
        var sameWeights = continuedSession.Model.GetCheckpointParameterEntries()
            .Select(entry => new AdamWParameterBinding(entry.Key, entry.Parameter))
            .ToArray();
        var freshOptimizer = new AdamW(weightDecay: fixture.TrainingConfig.WeightDecay);
        var freshState = freshOptimizer.ExportPortableState(sameWeights);
        Assert.Equal(0, freshState.Step);
        Assert.Empty(freshState.Entries);
        Assert.NotEqual(saved.Value.OptimizerState.ToBytes(), freshState.ToBytes());

        // A session without a saved state still begins with a new AdamW.
        var freshSession = factory.Create("BUG");
        Assert.True(freshSession.IsSuccess, freshSession.ErrorMessage);
        var freshSaved = freshSession.Value!.SaveSupervisedOnlyContinuation();
        Assert.True(freshSaved.IsSuccess, freshSaved.ErrorMessage);
        Assert.Equal(0, freshSaved.Value!.OptimizerState.Step);
        Assert.Empty(freshSaved.Value.OptimizerState.Entries);
        Assert.Equal(
            continuedSession.Model.GetCheckpointParameterEntries()[0].Parameter.Value.Data,
            freshSession.Value.Model.GetCheckpointParameterEntries()[0].Parameter.Value.Data);

        // The former live state of the first session, before the refusal.
        var liveBefore = source.SaveSupervisedOnlyContinuation();
        Assert.True(liveBefore.IsSuccess, liveBefore.ErrorMessage);
        var liveBeforeBytes = liveBefore.Value!.OptimizerState.ToBytes();

        // A foreign parameter name is rejected before the live moments are replaced.
        var wrongKey = SupervisedOnlyContinuationCheckpoint.FromOptimizerState(
            WithReplacedKey(saved.Value.OptimizerState, "not-a-loaded-parameter"));
        Assert.True(wrongKey.IsSuccess, wrongKey.ErrorMessage);
        var wrongKeyImport = source.ImportSupervisedOnlyContinuation(wrongKey.Value);
        Assert.False(wrongKeyImport.IsSuccess);
        Assert.Equal(AdamW.ImportKeyNotBoundCode, wrongKeyImport.ErrorCode);

        // A negative second moment is rejected by the same import, before the replacement.
        var negativeSecond = SupervisedOnlyContinuationCheckpoint.FromOptimizerState(
            WithReplacedLastSecondMoment(saved.Value.OptimizerState, -1f));
        Assert.True(negativeSecond.IsSuccess, negativeSecond.ErrorMessage);
        var refused = source.ImportSupervisedOnlyContinuation(negativeSecond.Value);
        Assert.False(refused.IsSuccess);
        Assert.Equal(
            AdamWPortableParameterState.MomentValueInvalidCode,
            refused.ErrorCode);
        Assert.Contains("равен -1", refused.ErrorMessage);

        // After both refusals the step and the values of the first session's moments are the same.
        var liveAfter = source.SaveSupervisedOnlyContinuation();
        Assert.True(liveAfter.IsSuccess, liveAfter.ErrorMessage);
        Assert.Equal(liveBefore.Value.OptimizerState.Step, liveAfter.Value!.OptimizerState.Step);
        Assert.Equal(liveBeforeBytes, liveAfter.Value.OptimizerState.ToBytes());

        var restoredEntry = continuedState.Value.OptimizerState.Entries[0];
        Console.WriteLine(
            "restoredStep=" + continuedState.Value.OptimizerState.Step
            + " freshStep=" + freshState.Step
            + " restoredEntries=" + continuedState.Value.OptimizerState.Entries.Count
            + " freshEntries=" + freshState.Entries.Count
            + " restoredFirstMoment0=" + restoredEntry.FirstMoment[0]
            + " restoredSecondMoment0=" + restoredEntry.SecondMoment[0]);
    }

    // A copy of the state with a foreign name. The shape and the numbers stay the former ones.
    private static AdamWPortableState WithReplacedKey(
        AdamWPortableState source,
        string key)
    {
        var entries = source.Entries.ToArray();
        var first = entries[0];
        entries[0] = new AdamWPortableParameterState(
            key,
            first.Dimensions.ToArray(),
            first.FirstMoment.ToArray(),
            first.SecondMoment.ToArray());
        return new AdamWPortableState(source.FormatVersion, source.Step, entries);
    }

    // A copy of the state in which the last coordinate of the second moment is replaced.
    // The historical constructor does not check the numbers; the refusal must be made by the import.
    private static AdamWPortableState WithReplacedLastSecondMoment(
        AdamWPortableState source,
        float replacement)
    {
        var entries = source.Entries.ToArray();
        var last = entries[^1];
        var secondMoment = last.SecondMoment.ToArray();
        secondMoment[^1] = replacement;
        entries[^1] = new AdamWPortableParameterState(
            last.Key,
            last.Dimensions.ToArray(),
            last.FirstMoment.ToArray(),
            secondMoment);
        return new AdamWPortableState(source.FormatVersion, source.Step, entries);
    }
}
