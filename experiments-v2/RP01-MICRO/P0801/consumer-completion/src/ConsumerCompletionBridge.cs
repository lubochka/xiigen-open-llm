// The bridge of the completion check R28-S1 to the closed product entries of the token output.
//
// Why it is needed. The product overload with an explicit random number generator
// C:/Projects/llm_mvp_core/09.Inference/Sampler.cs::Sample(Tensor, Random, float, int, float)
// and the internal constructor
// C:/Projects/llm_mvp_core/09.Inference/TextGenerator.cs::TextGenerator(model, tokenizer, cacheFactory, sampler)
// (lines 58..72) are declared closed and are visible only to the assembly named
// LlmFromScratch.Tests (line 11 of the file TextGenerator.cs). Therefore this
// single file lies in an assembly with the same name: it copies NOTHING from the
// product, changes nothing in it and only passes the call on.
//
// The difference from the former bridge of the neighbouring experiment: here the text generator is not merely
// built, it is returned outside, so that the completion check really RUNS
// an output through it. The construction of an object is not considered a proof.
//
// The product code, the product tests and the former results are not changed.

using Inference; // The product token sampler and the text generator are taken from here.
using TensorCore.Core; // The logits tensor is taken from here.
using Tokenizer; // The product's text tokenizer is taken from here.
using TransformerModel; // The model and the key-value cache are taken from here.

namespace P0801ConsumerBridge;

/// <summary>The only point of the completion check's access to the closed product entries of the token output.</summary>
public static class ConsumerCompletionBridge
{
    /// <summary>
    /// The very token sampling function that the product text generator
    /// calls by default. It is returned as a value so that one can see: this is
    /// precisely the product algorithm and not a copy of it.
    /// </summary>
    public static Func<Tensor, Random, float, int, float, int> ProductSampler => Sampler.Sample;

    /// <summary>
    /// The real product text generator with the sampling function passed to it.
    /// It is returned outside: the actual output of a token is performed through it.
    /// </summary>
    public static TextGenerator CreateGeneratorWithSampler(
        LlmModel model, BpeTokenizer tokenizer,
        Func<Tensor, Random, float, int, float, int> sampler)
        => new TextGenerator(model, tokenizer, layers => new KvCache(layers), sampler);
}
