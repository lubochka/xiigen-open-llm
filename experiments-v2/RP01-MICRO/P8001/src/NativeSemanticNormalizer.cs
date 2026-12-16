// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

// AN EXACT EXPERIMENTAL COPY of the normalizer that the original experiment E20
// calls as SemanticNormalizer.Normalize (the alias is declared in
// 35.ExperimentsV2/GlobalUsings.cs line 10 -> SemanticCompiler.SemanticNormalizer).
//
// The origin of the body of Normalize:
//   C:/Projects/llm_mvp_core/12.SemanticCompiler/Compression/SemanticNormalizer.cs
//   SHA256 of the original: f6f683ad424c769fb885974374a0e0923db8ad3390b350e71fc5c0ba06cc75b3
// The origin of the list of stop words and of the truncation of endings (lines 114-137):
//   C:/Projects/llm_mvp_core/12.SemanticCompiler/Compression/SemanticTokenizerPipeline.cs
//   SHA256 of the original: 858cde2b70e5699e19227a7c94600cabee702fd92efc8cbaccf42c781e172484
//
// The differences of the copy from the originals: only the namespace and the fact that two members
// (IsStopword, Stem) are moved from the class of the tokenization pipeline into this same file
// so that the isolated host does not pull in the parsing of the syntax tree (Roslyn) and
// the chain of product projects, part of which is now being edited by a parallel session.
// The rules of splitting the text, the set of stop words, the list of endings and the length thresholds
// are copied verbatim; the behaviour of Normalize is not changed.

using System.Text.RegularExpressions;

namespace P8001Experiment;

// SemanticNormalizer converts plain-text prompts to normalized word lists.
// E15: +9.7% perplexity reduction via stopword removal + suffix stemming.
public static class NativeSemanticNormalizer
{
    private static readonly Regex SplitPattern = new(@"[^a-zA-Z]+", RegexOptions.Compiled);

    public static List<string> Normalize(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return [];
        return SplitPattern.Split(text.ToLowerInvariant())
            .Where(w => w.Length >= 2)
            .Where(w => !IsStopword(w))
            .Select(Stem)
            .Where(w => w.Length >= 2)
            .ToList();
    }

    // ── Stopwords ─────────────────────────────────────────────────────────────

    private static readonly HashSet<string> Stopwords = new(StringComparer.OrdinalIgnoreCase)
    {
        "a","an","the","of","in","on","at","by","for","with","about","from","to",
        "into","through","is","are","was","were","be","been","being",
        "have","has","had","do","does","did","can","could","will","would","shall","should",
        "may","might","must","need","used","let","get","got","i","we","it","its",
        "and","or","but","not","no","as","if","so","then","else","this","that",
    };

    public static bool IsStopword(string w) => Stopwords.Contains(w);

    // ── Dictionary-free stemmer (suffix stripping, E15) ──────────────────────

    public static string Stem(string word)
    {
        string[] suffixes = ["isation","ization","nesses","ments","tions","ings",
                             "ness","ment","tion","ing","ful","ous","ive","ed","er","ly"];
        foreach (var s in suffixes)
            if (word.Length > s.Length + 3 && word.EndsWith(s, StringComparison.OrdinalIgnoreCase))
                return word[..^s.Length];
        return word;
    }
}
