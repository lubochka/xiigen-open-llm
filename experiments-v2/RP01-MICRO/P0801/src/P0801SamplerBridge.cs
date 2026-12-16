// The bridge of experiment P08-PRIMARY-01 to the closed product entries of the sampling of the next token.
//
// Why it is needed. The product overload with an explicit random number generator
// C:/Projects/llm_mvp_core/09.Inference/Sampler.cs::Sample(Tensor, Random, float, int, float)
// and the internal constructor
// C:/Projects/llm_mvp_core/09.Inference/TextGenerator.cs::TextGenerator(model, tokenizer, cacheFactory, sampler)
// are declared internal and are visible only to the assembly named LlmFromScratch.Tests
// (line 11 of the file TextGenerator.cs). Therefore this single file lies in
// an assembly with the same name, copies NOTHING from the product and changes nothing
// in it: it only passes the call on, into the real product code.
//
// What it does NOT do: it does not repeat the sampling algorithm, does not edit the product, does not
// replace the order of the filters and does not pass the right answer into the generation.

using Inference;
using TensorCore.Core;
using Tokenizer;
using TransformerModel;

namespace P0801Bridge;

/// <summary>The only point of the experiment's access to the closed product entries of the token output.</summary>
public static class P0801SamplerBridge
{
    /// <summary>
    /// The very sampling function that the product text generator calls
    /// by default. It is returned as a value so that one can see: the type matches
    /// the one that the generator's internal constructor accepts.
    /// </summary>
    public static Func<Tensor, Random, float, int, float, int> ProductSampler => Sampler.Sample;

    /// <summary>
    /// Arm A: THE REAL product token sampling, called as it is, with an explicitly
    /// passed random number generator and without logic of its own.
    /// </summary>
    public static int SampleWithProductSampler(
        Tensor logits, Random random, float temperature, int topK, float topP)
        => Sampler.Sample(logits, random, temperature, topK, topP);

    /// <summary>
    /// The construction of the product text generator with a substituted way of sampling.
    /// In this experiment it is only BUILT: in this way it is checked that both functions of the arms
    /// fit the product seam by type. No generation is performed through it,
    /// because the finite budget of the model's forward passes is already spent
    /// by the common readings before and after the training.
    /// </summary>
    public static TextGenerator CreateGeneratorWithSampler(
        LlmModel model, BpeTokenizer tokenizer,
        Func<Tensor, Random, float, int, float, int> sampler)
        => new TextGenerator(model, tokenizer, layers => new KvCache(layers), sampler);
}
