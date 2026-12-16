// Experiment one hundred and twenty, the subcase "a negation in the name of a method is not deleted by the list
// of function words". A narrow copy of the sequence of calls of the product first
// level of the compression of meaning.
//
// WHAT THE FIRST LEVEL OF COMPRESSION IS IN HUMAN WORDS. The product takes the name
// of a C# method, cuts it into words by the capital letters, throws out the function
// words and cuts off the endings. Of the name IsNotEmpty one word "empty" is left
// because "is" and "not" stand in the list of function words. The name IsEmpty gives
// the very same word. The negation disappears even before training.
//
// WHY A COPY IS NEEDED AND NOT A CALL OF THE PRODUCT WITH A PARAMETER. The product method
// of the first level (35.ExperimentsV2/Infrastructure/SemanticTokenizerPipeline.cs,
// lines 32-37) does not accept a parameter "which words to keep", and the list itself
// of function words is closed for reading from outside (the same place, lines 118-125: the field
// private static readonly Stopwords). Therefore arm B repeats exactly the same
// sequence of calls and differs by exactly one condition.
//
// WHAT EXACTLY IS COPIED AND WHAT STAYED THE PRODUCT'S. Only
// the sequence of four steps is copied. All four steps are performed by the product code
// by a reference to the project:
//   the split of a name into words   : SemanticTokenizerPipeline.Level0Tokens (line 20)
//   the check for a function word    : SemanticTokenizerPipeline.IsStopword (line 127)
//   the cutting of an ending         : SemanticTokenizerPipeline.Stem (line 131)
//   the threshold of the word length : the same threshold "not shorter than two letters" (line 36)
// There is no own arithmetic and no own vocabulary in this file.

using ExperimentsV2;

namespace P12001Experiment;

// The two arms of the first level of compression: the product one and the one with the negation kept.
public static class NegationKeepingLevel1Copy
{
    // Exactly two words that arm B frees from the list of function words.
    // This is the only factor of the experiment. Nothing more changes in the list.
    private static readonly string[] ExemptNegations = ["not", "no"];

    // The check "this is one of the two freed negations".
    public static bool IsExemptNegation(string word)
    {
        foreach (var exempt in ExemptNegations)
            if (string.Equals(word, exempt, StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }

    // Arm A is a mirror of the product sequence WITHOUT changes.
    // Needed for a comparison: the stream of words of this copy must match the stream of words
    // of the product method itself word for word. If it did not match, the copy is wrong,
    // and the experiment proves nothing about the product.
    public static List<string> Level1TokensProductMirror(string csharpSource)
        => SemanticTokenizerPipeline.Level0Tokens(csharpSource)
            .Where(w => !SemanticTokenizerPipeline.IsStopword(w))
            .Select(SemanticTokenizerPipeline.Stem)
            .Where(w => w.Length >= 2)
            .ToList();

    // Arm B is the same sequence with the only difference: a word
    // is considered a function word only if it is one AND is not one of the two
    // freed negations.
    public static List<string> Level1TokensKeepingNegation(string csharpSource)
        => SemanticTokenizerPipeline.Level0Tokens(csharpSource)
            .Where(w => !(SemanticTokenizerPipeline.IsStopword(w) && !IsExemptNegation(w)))
            .Select(SemanticTokenizerPipeline.Stem)
            .Where(w => w.Length >= 2)
            .ToList();
}
