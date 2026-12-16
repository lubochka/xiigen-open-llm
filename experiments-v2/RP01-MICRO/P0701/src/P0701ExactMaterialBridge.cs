// The bridge of experiment P07-PRIMARY-01 to the closed product entry of the pair preparation.
//
// Why it is needed. The product entry
// C:/Projects/llm_mvp_core/11.DPO/Models/DpoExactPairMaterial.cs::CreateBatch
// is declared as internal static, that is, it is visible only to the "friend" assemblies
// listed in 11.DPO/DPO.csproj. One of these assemblies is called
// ContinuousLearning. Therefore this single file lies in an assembly with the same
// name, copies NOTHING from the product and changes nothing in it: it only
// passes the call on, into the real product code.
//
// What it does NOT do: it does not repeat the algorithm, does not edit the product, does not replace
// the check of the material and does not open the door of the permit to change the weights:
// the weights do not change in this experiment at all.

using DPO.Models;
using Tokenizer;

namespace ContinuousLearning.P0701;

/// <summary>The only point of the experiment's access to the product's pair preparation.</summary>
public static class P0701ExactMaterialBridge
{
    /// <summary>
    /// Calls THE REAL product DpoExactPairMaterial.CreateBatch without
    /// a change of the arguments and without logic of its own.
    /// </summary>
    public static DpoBatch CreateBatch(
        BpeTokenizer tokenizer,
        string prompt,
        string chosen,
        string rejected,
        DpoTrainerPairAdmission admission)
        => DpoExactPairMaterial.CreateBatch(tokenizer, prompt, chosen, rejected, admission);
}
