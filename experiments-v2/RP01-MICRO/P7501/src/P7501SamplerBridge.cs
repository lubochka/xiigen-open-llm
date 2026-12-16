// The bridge of the experiment "the choice of the sign of the result" (the card about the remainder of the protective return
// of the sampler, number 75, subcase 75.1, passport P75-PRIMARY-01) to the private
// product inputs of giving out a token.
//
// Why it is needed. The product overload with an explicit random number generator
// C:/Projects/llm_mvp_core/09.Inference/Sampler.cs::Sample(Tensor, Random, float, int, float),
// the product multinomial sampling
// C:/Projects/llm_mvp_core/09.Inference/Sampler.cs::MultinomialSample(Tensor, Random)
// and the internal entry point of the text generator with a substitution of the sampler
// C:/Projects/llm_mvp_core/09.Inference/TextGenerator.cs::TextGenerator(model, tokenizer, cacheFactory, sampler)
// (lines 58..73) are declared private and are visible only to the assembly with the name
// LlmFromScratch.Tests (line 11 of the file TextGenerator.cs). Therefore this
// single file lies in an assembly with the same name.
//
// What it does: it copies nothing from the product, changes nothing in the product and
// only passes the call further, into the real product code. Thanks to this
// arm B is literally the present product remainder of the protective return and not
// a retelling of it.
//
// What it does NOT do: it does not repeat the sampling algorithm, does not edit the order of the cut-offs,
// does not pass the right answer into the generation and does not create a new training.

using Inference;        // The product token sampler, the text generator and the key-value cache are taken from here.
using TensorCore.Core;  // The tensor of logits and probabilities is taken from here.
using Tokenizer;        // The product text tokenizer is taken from here.
using TransformerModel; // The model itself is taken from here.

namespace P7501Bridge;

/// <summary>The only point of the experiment's access to the closed product entries of the token output.</summary>
public static class P7501SamplerBridge
{
    /// <summary>
    /// The very token sampling function that the product text generator
    /// calls by default. It is returned as a value so that one can see: this is
    /// precisely the product algorithm and not a copy of it.
    /// </summary>
    public static Func<Tensor, Random, float, int, float, int> ProductSampler => Sampler.Sample;

    /// <summary>
    /// The full product path of giving out a token: the temperature, the cut by the number
    /// of candidates, the cut by the sum of probabilities and the multinomial sampling,
    /// everything by the present product code with an explicitly passed generator.
    /// </summary>
    public static int ProductSample(
        Tensor logits, Random random, float temperature, int topK, float topP)
        => Sampler.Sample(logits, random, temperature, topK, topP);

    /// <summary>
    /// The present product remainder of the protective return: this is arm B.
    /// It is called directly on the ready distribution of probabilities so that the only
    /// difference from arm A stays the multinomial sampling itself.
    /// </summary>
    public static int ProductMultinomialSample(Tensor probs, Random random)
        => Sampler.MultinomialSample(probs, random);

    /// <summary>
    /// The real product text generator with the passed sampling function.
    /// It is returned outside: the actual output of a token is performed through it and
    /// not only the creation of an object. The creation of a bridge is not considered a proof.
    /// </summary>
    public static TextGenerator CreateGeneratorWithSampler(
        LlmModel model, BpeTokenizer tokenizer,
        Func<Tensor, Random, float, int, float, int> sampler)
        => new TextGenerator(model, tokenizer, layers => new KvCache(layers), sampler);

    /// <summary>The ordinary product text generator without a substitution: it performs the reading of the answer before training.</summary>
    public static TextGenerator CreateProductGenerator(LlmModel model, BpeTokenizer tokenizer)
        => new TextGenerator(model, tokenizer);
}
