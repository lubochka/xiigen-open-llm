// The only new logic of the ninety-ninth experiment.
//
// There is neither a copy of the vocabulary training nor a copy of the text parsing here: they
// are performed by the real product class through a reference to the project. Only
// the sequence of calls of the ASSEMBLY BACK is copied, because without a copy
// it is impossible either to calibrate the meter or to show the correction without changing
// the product.
//
// THE SOURCE OF THE COPY, verbatim:
//   file   C:/Projects/llm_mvp_core/01.Tokenizer/BpeTokenizer.cs
//   method  BpeTokenizer.Decode
//   lines 139-144, of them the body is lines 141-143:
//
//       var bytes = tokens.SelectMany(t =>
//           _vocab.TryGetValue(t, out var b) ? b : Array.Empty<byte>()).ToArray();
//       return Encoding.UTF8.GetString(bytes);
//
// The vocabulary in the product is private (the field _vocab, line 23), so the bytes of the tokens
// are taken from the canonical artifact: the public writing method
// BpeTokenizer.Save(Stream) (line 162) and the public parsing of the same artifact
// BpeTokenizer.ValidateAndLoadCanonicalArtifact (lines 244-394). This is not
// a roundabout way but the very idiom that the product itself uses:
// 09.Inference/TextGenerator.cs, lines 176-180.

using System.Text;
using System.Text.Json;
using Tokenizer;

namespace P9901Experiment;

/// What the assembly back returned: either bytes or a refusal with the exact place.
public sealed class DecodeOutcome
{
    // Success: the text is assembled, there is no refusal.
    public static DecodeOutcome Ok(byte[] bytes, string text) =>
        new() { Accepted = true, Bytes = bytes, Text = text };

    // Refusal: not a single byte is given out, the place is named exactly.
    public static DecodeOutcome Refused(int position, int tokenId, int vocabSize) =>
        new()
        {
            Accepted = false,
            Bytes = Array.Empty<byte>(),
            Text = string.Empty,
            ErrorCode = "TOKENIZER_DECODE_UNKNOWN_TOKEN_ID",
            FailedPosition = position,
            FailedTokenId = tokenId,
            VocabSizeAtFailure = vocabSize
        };

    public bool Accepted { get; private init; }
    public byte[] Bytes { get; private init; } = Array.Empty<byte>();
    public string Text { get; private init; } = string.Empty;
    public string? ErrorCode { get; private init; }
    public int FailedPosition { get; private init; } = -1;
    public int FailedTokenId { get; private init; }
    public int VocabSizeAtFailure { get; private init; }
}

/// The vocabulary extracted from the canonical artifact of the product.
/// Both experimental decoders need it; it decides nothing itself.
public sealed class ExtractedVocabulary
{
    private readonly Dictionary<int, byte[]> _tokens;

    private ExtractedVocabulary(Dictionary<int, byte[]> tokens) => _tokens = tokens;

    public int Count => _tokens.Count;

    public bool TryGet(int tokenId, out byte[] bytes) => _tokens.TryGetValue(tokenId, out bytes!);

    /// Write the vocabulary by the product method and read its bytes back.
    /// The form of the artifact is two parts, "Vocab" (number -> bytes in base64) and
    /// "Merges"; it is set by SerializeCanonicalState, lines 556-576.
    public static ExtractedVocabulary FromProductArtifact(BpeTokenizer tokenizer)
    {
        using var artifact = new MemoryStream();
        tokenizer.Save(artifact);                       // the product write, line 162
        artifact.Position = 0;
        using var document = JsonDocument.Parse(artifact);
        var tokens = new Dictionary<int, byte[]>();
        foreach (var property in document.RootElement.GetProperty("Vocab").EnumerateObject())
        {
            tokens[int.Parse(property.Name)] = Convert.FromBase64String(property.Value.GetString()!);
        }
        return new ExtractedVocabulary(tokens);
    }
}

public static class StrictDecode
{
    /// ARM A, a verbatim copy without a single change of meaning.
    ///
    /// It exists only for calibrating the meter: its output must
    /// match the output of the real product method byte for byte on ALL
    /// streams, including the streams with an unknown number. If it does not match,
    /// the extraction of the vocabulary is wrong, and all numbers of arm B are invalid.
    ///
    /// A copy of lines 141-143 of the file 01.Tokenizer/BpeTokenizer.cs.
    public static DecodeOutcome CopyOfProductDecode(ExtractedVocabulary vocabulary, List<int> tokens)
    {
        var bytes = tokens.SelectMany(t =>
            vocabulary.TryGet(t, out var b) ? b : Array.Empty<byte>()).ToArray();
        return DecodeOutcome.Ok(bytes, Encoding.UTF8.GetString(bytes));
    }

    /// ARM B, the proposed correction: exactly one changed meaning.
    ///
    /// The only difference from lines 141-143: before a single byte is
    /// assembled, every number is compared with the vocabulary. On an unknown number
    /// a refusal with its position and value is returned, and nothing is given
    /// out. On a lawful stream the order of the bytes and the way of joining them are the same,
    /// so the result must stay byte for byte the former one.
    ///
    /// The check "is the number known" is deliberately taken by the vocabulary and not by
    /// the boundary of the size: this is strictly more honest than the comparison with the vocabulary size
    /// that the product itself uses in the detailed generation mode
    /// (09.Inference/TextGenerator.cs, line 230), and it also catches
    /// a vocabulary with gaps in the numbers.
    public static DecodeOutcome FixedDecode(ExtractedVocabulary vocabulary, List<int> tokens)
    {
        for (var position = 0; position < tokens.Count; position++)
        {
            if (!vocabulary.TryGet(tokens[position], out _))
            {
                return DecodeOutcome.Refused(position, tokens[position], vocabulary.Count);
            }
        }

        var bytes = tokens.SelectMany(t =>
            vocabulary.TryGet(t, out var b) ? b : Array.Empty<byte>()).ToArray();
        return DecodeOutcome.Ok(bytes, Encoding.UTF8.GetString(bytes));
    }

    /// ARM B, the guard variant on top of the UNCHANGED product method.
    ///
    /// The bytes here are assembled by the product itself, so the byte-for-byte match on
    /// lawful streams is not measured but guaranteed by construction. This
    /// is said directly so that the guarantee is not passed off as a measurement. The variant
    /// is needed to show that the guard can be implemented without an edit of the product too,
    /// on the side of the caller.
    public static DecodeOutcome GuardedProductDecode(
        BpeTokenizer tokenizer,
        ExtractedVocabulary vocabulary,
        List<int> tokens)
    {
        for (var position = 0; position < tokens.Count; position++)
        {
            if (!vocabulary.TryGet(tokens[position], out _))
            {
                return DecodeOutcome.Refused(position, tokens[position], vocabulary.Count);
            }
        }

        var text = tokenizer.Decode(tokens);            // the product method, lines 139-144
        return DecodeOutcome.Ok(Encoding.UTF8.GetBytes(text), text);
    }
}
