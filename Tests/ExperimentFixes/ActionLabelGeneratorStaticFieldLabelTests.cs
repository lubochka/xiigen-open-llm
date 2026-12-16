// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Q18. A confirmed static field has no instance to check, so the ordinary
// labeler must not call it a missing null check. An instance member with no
// null guard keeps that label. The two unseen collision sources stay on the
// same frequency vector.

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Reflection;
using SemanticCompiler;
using SemanticCompiler.Prediction;
using Xunit.Abstractions;

public sealed class ActionLabelGeneratorStaticFieldLabelTests
{
    // The output receiver of the run. It is needed because the readings printed through
    // Console leave the test host in the code page of the Windows console, and
    // Russian letters in the log turn into question marks. Through this receiver
    // the readings get into the results file of the run as they are.
    private readonly ITestOutputHelper _output;

    // xUnit passes the output receiver into the constructor.
    public ActionLabelGeneratorStaticFieldLabelTests(ITestOutputHelper output) => _output = output;

    // Small static-field example from the card fixture. V is a static field.
    private const string StaticFieldSource =
        "class StaticBox1 { public static int V; } class StaticReader1 { static int F1() { return StaticBox1.V; } }";

    // The instance member used by the existing guard: string.Length, no null condition.
    private const string InstanceMemberSource =
        "public sealed class C { public void Process(string s) { var len = s.Length; } }";

    // Unseen pair from the same fixture. The frequency vector does not record static.
    private const string CollisionStaticSource =
        "class SameBox { public static int V; } class SameReader { static int F(SameBox b) { return SameBox.V; } }";

    private const string CollisionInstanceSource =
        "class SameBox { public int V; } class SameReader { static int F(SameBox b) { return b.V; } }";

    [Fact]
    public void ActionLabelGeneratorOmitsNullCheckForConfirmedStaticField()
    {
        // Measure only the ordinary label call, first the static field, then string.Length.
        var staticLabel = MeasureLabel(StaticFieldSource, out var staticBytes);
        var instanceLabel = MeasureLabel(InstanceMemberSource, out var instanceBytes);

        // The printed byte counts are the measurement. They are not expected constants.
        Console.WriteLine(
            $"static_field_example label={staticLabel} name={ActionLabelGenerator.Labels[staticLabel]} allocated_bytes={staticBytes}");
        Console.WriteLine(
            $"instance_string_Length label={instanceLabel} name={ActionLabelGenerator.Labels[instanceLabel]} allocated_bytes={instanceBytes}");

        // The static field falls through to the residual label.
        Assert.Equal(ActionLabelGenerator.ADD_METHOD, staticLabel);
        // The instance member is still a null-check lesson.
        Assert.Equal(ActionLabelGenerator.ADD_NULL_CHECK, instanceLabel);

        // Same feature builder, unchanged. Identical vectors mean the reader still collides.
        var collisionStatic = ActionLabelGenerator.FeatureVector(CollisionStaticSource);
        var collisionInstance = ActionLabelGenerator.FeatureVector(CollisionInstanceSource);
        var identical = collisionStatic.Length == collisionInstance.Length;
        for (var index = 0; identical && index < collisionStatic.Length; index++)
            identical = collisionStatic[index] == collisionInstance[index];

        Console.WriteLine($"qcs_qci_feature_vectors_identical={identical}");
        Assert.True(identical);
    }

    // The separate channel of the static field reaches the trainable consumer.
    //
    // WHAT WAS WRONG, IN HUMAN TERMS. The difference between an access to a
    // confirmed static field and an access to an instance field was known
    // only to the training label generator. The feature vector counts exclusively
    // the fractions of syntax kinds, and for these two sources the kinds and their fractions match
    // bit for bit: this is asserted by the check above in this same file. Therefore
    // both sources reached the trainable consumer as ONE AND THE SAME input with
    // two different correct labels, and it could not tell them apart in principle:
    // it was learning from contradictory examples.
    //
    // WHAT IS CHECKED HERE. Through an ordinary caller, the real facade
    // training writer and the real facade reader, not an internal helper,
    // the same two sources now get DIFFERENT answers: a static field
    // has no instance that could be null, so advice about a null
    // check is not due to it, while it is due to an instance field.
    //
    // WHAT THIS CHECK DOES NOT PROVE. This is not generalisation to unfamiliar families
    // and not a measurement of quality. The preservation of the measured experiment (the vector, the order
    // of positions, the cosine, the number of neighbours, family recognition) is proven by the former
    // checks of narrowing the null reference label, not by this one.
    [Fact]
    public void StaticFieldChannelReachesTheTrainedConsumer_SoTheCollisionSourcesDiffer()
    {
        // First the very cause of the collision is repeated: the inputs are indistinguishable.
        var staticVector = ActionLabelGenerator.FeatureVector(CollisionStaticSource);
        var instanceVector = ActionLabelGenerator.FeatureVector(CollisionInstanceSource);
        // The length of the vector is not changed by the channel edit: the channel goes alongside the vector.
        Assert.Equal(staticVector.Length, instanceVector.Length);
        // Bit for bit equality of every fraction: by the vector the consumer cannot tell them apart.
        for (var index = 0; index < staticVector.Length; index++)
            Assert.Equal(
                BitConverter.SingleToInt32Bits(staticVector[index]),
                BitConverter.SingleToInt32Bits(instanceVector[index]));

        // One cold facade: reading of the file label is on, the foreign units are off.
        var facade = new SemanticCompilerFacade(options: new SemanticCompilerOptions
        {
            UseFileActionKnn = true,       // switches on the file label reader
            UseRegexPreprocessor = false,  // extraneous transformations are off
            UseMethodKnn = false,          // a foreign unit takes no part in the run
            UseStructuralKnn = false       // a foreign unit takes no part in the run
        });

        // The real product reader is taken by the exact signature, not copied.
        var reader = typeof(SemanticCompilerFacade).GetMethod(
            "PredictFileAction",
            BindingFlags.Instance | BindingFlags.NonPublic,
            [typeof(string), typeof(StackLabel)]);
        // The absence of the reader is an error in setting up the check, not a failure of the product.
        Assert.NotNull(reader);

        // A literally minimal training set: exactly four rows, that is, the live
        // threshold of the reader, and all four already lie in this file. Two values of the channel
        // are represented, otherwise there would be nothing to check the candidate selection on.
        var trainingSources = new[]
        {
            StaticFieldSource, InstanceMemberSource, CollisionStaticSource, CollisionInstanceSource
        };

        // Exactly one real training run through the facade writer.
        facade.TrainFileActionKnn(trainingSources);

        // The same reader on the same facade, the language is given explicitly: first the static field.
        var staticAnswer = reader!.Invoke(facade, [CollisionStaticSource, StackLabel.CSharp]) as string;
        // Then an instance field with a similar body and the same vector.
        var instanceAnswer = reader!.Invoke(facade, [CollisionInstanceSource, StackLabel.CSharp]) as string;

        // Both actual answers go into the run log, not only the result of the comparison.
        _output.WriteLine($"ответ на обращение к подтверждённому статическому полю={staticAnswer ?? "(молчит)"}");
        _output.WriteLine($"ответ на обращение к полю экземпляра={instanceAnswer ?? "(молчит)"}");

        // A static field has no instance: advice about a null check is not due.
        Assert.Equal(ActionLabelGenerator.Labels[ActionLabelGenerator.ADD_METHOD], staticAnswer);
        // The instance field has no protection: advice about a null check is due.
        Assert.Equal(ActionLabelGenerator.Labels[ActionLabelGenerator.ADD_NULL_CHECK], instanceAnswer);
        // The main assertion: with indistinguishable vectors the answers are now different.
        Assert.NotEqual(staticAnswer, instanceAnswer);
    }

    // Bytes allocated on this thread by one Label(string) call.
    private static int MeasureLabel(string source, out long allocatedBytes)
    {
        var before = GC.GetAllocatedBytesForCurrentThread();
        var label = ActionLabelGenerator.Label(source);
        allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - before;
        return label;
    }
}
