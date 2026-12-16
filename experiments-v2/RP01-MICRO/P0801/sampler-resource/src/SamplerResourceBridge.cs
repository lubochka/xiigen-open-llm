// The bridge of the resource measurement R28-S1 to the closed product entry of the token choice.
//
// Why it is needed. The product overload with an explicit random number generator
// C:/Projects/llm_mvp_core/09.Inference/Sampler.cs::Sample(Tensor, Random, float, int, float)
// is declared closed (internal) and is visible only to the assembly named
// LlmFromScratch.Tests (09.Inference/TextGenerator.cs, line 11). The open
// overload takes the shared random number generator and does not allow repeating one and
// the same set of random values in both arms, so for an honest comparison
// precisely the closed one is needed. This single file lies in an assembly with the same name:
// it copies NOTHING from the product and changes nothing in it, it only
// passes the call on.
//
// The product code, the product tests, the original host of experiment P0801, the host of the
// completion check consumer-completion and the former results are not changed.

using Inference; // The product token sampler is taken from here.
using TensorCore.Core; // The logits tensor is taken from here.

namespace P0801SamplerResourceBridge;

/// <summary>The only point of the resource measurement's access to the closed product token choice.</summary>
public static class SamplerResourceBridge
{
    /// <summary>
    /// The very token choice function that now stands in the product: first
    /// the cut-off by the number of candidates, then the cut-off by the probability sum over
    /// those selected. It is returned as a value so that one can see: what is measured is
    /// the product algorithm and not a copy of it.
    /// </summary>
    public static Func<Tensor, Random, float, int, float, int> ProductSampler => Sampler.Sample;
}
