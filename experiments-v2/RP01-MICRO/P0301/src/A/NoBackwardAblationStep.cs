// Arm A of experiment P03-PRIMARY-01: a narrow experimental ablation of the backward pass.
//
// This is NOT the current behaviour of the product and not an old version of the application. This is
// a deliberately corrupted variant of ONE training step, assigned by the passport
// of the card: everything is as in the real step except the backward pass.
//
// The source from which this narrow copy was taken:
//   C:/Projects/llm_mvp_core/04.TrainingLoop/Trainer.cs,
//   the method TrainSupervisedNextTokenStep (lines 67..148).
// The product file is not changed; the copy lives only inside the host of the experiment.
//
// Exactly one difference from the native step is made:
//   the native step: forward pass -> loss -> BACKWARD PASS -> gradient norm
//                 clipping -> optimizer step -> clearing of the gradients;
//   this arm:        forward pass -> loss -> NO backward pass, all
//                 the allowed gradients are filled with zeros -> norm clipping ->
//                 optimizer step -> clearing of the gradients.
//
// The meaning of the control: with zero moments, zero gradients and zero
// weight decay the optimizer step must leave the allowed weights exactly
// the same. If they changed, the harness of the experiment is to blame and not the training,
// and such a run is declared unfit.

namespace P0301Experiment;

using TensorCore.Core; // The tensor, its shape and the same operations that the native step calls are taken from here.
using TensorCore.Layers; // The trainable number array of the model is taken from here.
using TrainingLoop; // The same training settings record that the native teacher receives is taken from here.
using TrainingLoop.Optimizers; // The product's AdamW optimizer is taken from here.
using TrainingLoop.Schedulers; // The same learning rate computation as inside the native teacher is taken from here.
using TransformerModel; // The model itself lives here.

/// <summary>The outcome of one step of arm A: the loss and the learning rate actually applied.</summary>
public sealed record NoBackwardStepOutcome(float Loss, float LearningRate, int TrainableParameterCount, int PredictedPositions);

/// <summary>
/// A narrow ablation of the native training step: everything is the same but without the backward
/// pass. The class is created only for arm A of this experiment.
/// </summary>
public static class NoBackwardAblationStep
{
    /// <summary>
    /// One training step without a backward pass. It repeats the order of actions
    /// of the native method, including the computation of the learning rate by the same schedule,
    /// so that exactly one examined factor differs between the arms.
    /// </summary>
    public static NoBackwardStepOutcome Run(
        LlmModel model,
        AdamW optimizer,
        TrainingConfig configuration,
        IReadOnlyList<int> tokenIds,
        float weight)
    {
        ArgumentNullException.ThrowIfNull(model); // There is no step without a model.
        ArgumentNullException.ThrowIfNull(optimizer); // There is no step without an optimizer.
        ArgumentNullException.ThrowIfNull(configuration); // The training settings must be the same as in arm B.
        ArgumentNullException.ThrowIfNull(tokenIds); // The training sequence must be passed.

        // The same bounds of the sequence length that the native step checks.
        if (tokenIds.Count < 2 || tokenIds.Count > model.Config.ContextLen + 1)
            throw new ArgumentOutOfRangeException(nameof(tokenIds), $"Длина последовательности должна быть от 2 до {model.Config.ContextLen + 1}.");

        // The same ban on a zero and a non-numeric lesson weight as in the native step.
        if (!float.IsFinite(weight) || weight <= 0f)
            throw new ArgumentOutOfRangeException(nameof(weight), "Вес урока должен быть конечным и положительным.");

        // The same check of the gradient norm clipping as in the native step.
        if (!float.IsFinite(configuration.GradClipNorm) || configuration.GradClipNorm <= 0f)
            throw new InvalidOperationException("Норма обрезки градиента должна быть конечной и положительной.");

        // The same control that each token number falls into the model's vocabulary.
        for (var index = 0; index < tokenIds.Count; index++)
            if (tokenIds[index] < 0 || tokenIds[index] >= model.Config.VocabSize)
                throw new ArgumentOutOfRangeException(nameof(tokenIds), $"Номер знака на месте {index} вне словаря модели.");

        // The input and the targets are built exactly as in the native step: the target of each position is
        // the next token of the sequence.
        var sequenceLength = tokenIds.Count - 1; // There is one predicted position fewer than there are tokens.
        var inputs = new int[sequenceLength]; // The input token numbers.
        var targets = new int[sequenceLength]; // The expected next token numbers.
        for (var index = 0; index < sequenceLength; index++)
        {
            inputs[index] = tokenIds[index]; // The input of a position is the current token.
            targets[index] = tokenIds[index + 1]; // The target of a position is the next token.
        }

        // The same selection of the number arrays allowed to be changed as in the native step.
        var trainableParameters = model.Parameters()
            .Where(parameter => parameter.Value.RequiresGrad)
            .ToArray();
        if (trainableParameters.Length == 0)
            throw new InvalidOperationException("Нет обучаемых параметров.");

        // A forward pass in training mode is the same call as in the real step.
        var logits = model.Forward(ToTensor(inputs, batch: 1, sequenceLength), training: true);

        // The loss is computed by the same product operations as in the native step:
        // flattening plus the cross entropy, then the weight of the lesson.
        var loss = CrossEntropyLoss(logits, targets) * weight;
        if (!float.IsFinite(loss))
        {
            ClearGradients(trainableParameters); // With a non-numeric loss the gradients are cleared the same way as in the native step.
            throw new InvalidOperationException("Потеря обучения не конечна.");
        }

        // THE ONLY difference from the native step: there is no call of BackwardLoss.
        // Instead of accumulated gradients zeros are put into all the allowed parameters,
        // as the passport of the experiment directly prescribed.
        foreach (var parameter in trainableParameters)
        {
            var value = parameter.Value; // The number array of the parameter itself.
            value.Grad ??= new Tensor(new float[value.Data.Length], value.Shape); // The place for the gradient is created if it does not exist yet.
            Array.Clear(value.Grad.Data, 0, value.Grad.Data.Length); // All the numbers of the gradient become zeros.
        }

        // From here on the order of actions fully matches the native step.
        TensorOps.ClipGradNorm(trainableParameters, configuration.GradClipNorm); // The gradient norm clipping.

        // The learning rate is taken by the same schedule and at the same step number
        // as in a fresh native teacher: its internal counter also starts from zero.
        var scheduler = new CosineWithWarmup(
            configuration.WarmupSteps,
            configuration.TotalSteps,
            configuration.MaxLr,
            configuration.MinLr);
        var learningRate = scheduler.GetLr(0); // Step number 0 is the first ordinary lesson of the arm.
        if (!float.IsFinite(learningRate) || learningRate <= 0f)
        {
            ClearGradients(trainableParameters); // The same clean-up as in the native step.
            throw new InvalidOperationException("Скорость обучения должна быть конечной и положительной.");
        }

        optimizer.Step(trainableParameters, learningRate); // The same optimizer call as in the native step.

        // The same check that the step did not produce non-numeric weights.
        if (trainableParameters.Any(parameter => parameter.Value.Data.Any(value => !float.IsFinite(value))))
        {
            ClearGradients(trainableParameters); // The clean-up before a refusal.
            throw new InvalidOperationException("Шаг обучения породил нечисловой параметр.");
        }

        ClearGradients(trainableParameters); // The gradients are cleared the same way as in the native step.

        return new NoBackwardStepOutcome(loss, learningRate, trainableParameters.Length, sequenceLength);
    }

    /// <summary>The same assembling of the input tensor from the token numbers as in the native step.</summary>
    private static Tensor ToTensor(int[] ids, int batch, int sequenceLength)
    {
        var data = ids.Select(id => (float)id).ToArray(); // The token numbers become the numbers of the tensor.
        return new Tensor(data, new TensorShape(batch, sequenceLength)); // The shape of one sequence.
    }

    /// <summary>The same loss that the native step computes: the product's operations, not mathematics of its own.</summary>
    private static float CrossEntropyLoss(Tensor logits, int[] targets)
    {
        var batch = logits.Shape.Dimensions[0]; // The number of sequences in the batch.
        var sequence = logits.Shape.Dimensions[1]; // The number of predicted positions.
        var vocabulary = logits.Shape.Dimensions[2]; // The width of the distribution equals the vocabulary size.
        var flatLogits = TensorOps.Reshape(logits, batch * sequence, vocabulary); // Flattening.
        return TensorOps.CrossEntropy(flatLogits, targets); // The product's cross entropy.
    }

    /// <summary>The same clearing of the gradients as in the native step.</summary>
    private static void ClearGradients(IEnumerable<Parameter> parameters)
    {
        foreach (var parameter in parameters)
            parameter.ZeroGrad(); // Each allowed parameter loses its accumulated gradient.
    }
}
