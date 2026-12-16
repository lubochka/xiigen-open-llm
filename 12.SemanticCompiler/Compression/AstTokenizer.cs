// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace SemanticCompiler;

// AstTokenizer extracts identifier words from C# source using Roslyn's AST.
// E01: +93% perplexity reduction vs BPE (Byte Pair Encoding) tokenization.
// Three levels of compression available: Level0 (raw), Level1 (E15), Level2 (E16).
public static class AstTokenizer
{
    // Level 0: raw identifier words — baseline used to measure E15 improvement
    public static IReadOnlyList<string> Tokenize(string csharpSource)
    {
        if (string.IsNullOrWhiteSpace(csharpSource))
            return Array.Empty<string>();
        return SemanticTokenizerPipeline.Level0Tokens(csharpSource).AsReadOnly();
    }

    // Level 1: stopword removal + suffix stemming (E15)
    public static IReadOnlyList<string> TokenizeNormalized(string csharpSource)
    {
        if (string.IsNullOrWhiteSpace(csharpSource))
            return Array.Empty<string>();
        return SemanticTokenizerPipeline.Level1Tokens(csharpSource).AsReadOnly();
    }

    // Level 2: semantic op families (E16)
    public static IReadOnlyList<string> TokenizeSemanticOps(string csharpSource)
    {
        if (string.IsNullOrWhiteSpace(csharpSource))
            return Array.Empty<string>();
        return SemanticTokenizerPipeline.Level2Tokens(csharpSource).AsReadOnly();
    }

    // A training path sensitive to name polarity: level-one tokenization in which negation
    // words are NOT treated as stopwords.
    //
    // Why a separate entry point rather than changing the existing ones. A trainable unit learning from name
    // words cannot distinguish "IsNotEmpty" from "IsEmpty" after "not" and "no" are removed:
    // the same words remain in its input. This is a measured logical recognition error. But globally
    // excluding these two words from the stopword set is costly, and that cost has also been measured:
    // the product evaluator's perplexity worsens by 24.27 percent. Therefore, ONLY this training
    // entry point supplies the exceptions; the three existing entry points and compression path remain byte-for-byte
    // unchanged and do not incur that cost.
    //
    // Why the exception set is immutable. This entry point reads the polarity set on every call,
    // so a corrupted set would also corrupt training without any error: a negation word
    // would simply stop reaching it. The set is frozen, so external mutation
    // is structurally impossible, not merely restricted by the reference type; the value read here
    // is therefore always exactly the two negation words specified by the product.
    //
    // What this entry point does NOT do: it does not declare any unit trained or switch any
    // existing caller. Connecting a specific trainable unit to this entry point is
    // a separate change with its own before/after measurement, because switching the shared path
    // would change already-recorded streams from other experiments.
    public static IReadOnlyList<string> TokenizeForPolaritySensitiveTraining(string csharpSource)
    {
        if (string.IsNullOrWhiteSpace(csharpSource))
            return Array.Empty<string>(); // An empty source yields an empty set, as with the existing entry points.

        // The polarity set is passed as an argument; the shared stopword set is untouched.
        return SemanticTokenizerPipeline
            .Level1Tokens(csharpSource, SemanticTokenizerPipeline.PolarityKeepWords)
            .AsReadOnly();
    }

    // Level 3: logical predicate string tokens (E17) — use LogicExtractor for integers
    public static IReadOnlyList<string> TokenizePredicates(string csharpSource)
    {
        if (string.IsNullOrWhiteSpace(csharpSource))
            return Array.Empty<string>();
        return SemanticTokenizerPipeline.Level3Tokens(csharpSource).AsReadOnly();
    }
}
