// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

// ─────────────────────────────────────────────────────────────────────────────
// The common adapter of the probe named by passport P71-PRIMARY-01 as new
// ("The new common adapter matches the probe source span with a prefix of the event
// stream. It does not receive the next gold event"). This is NOT a copy: all lines
// here are written for the experiment, so each of them carries a human comment.
//
// It does exactly three things:
//   1) cuts the source text of the exam before the first keyword token
//      `return` or `throw`, the same way for both arms (decision 2 of the architect);
//   2) separately, without showing it to the reader, obtains the reference by the kind of the node
//      of the code parse: the first return or throw statement node;
//   3) gives a diagnostic cut of an already ready list of events, to
//      check whether the probe assembled by the main rule matched the probe
//      assembled "by the list of events".
// ─────────────────────────────────────────────────────────────────────────────

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace P7101;

// The outcome of cutting the source text: the prefix itself and what exactly it was bounded by.
public sealed class TextProbe
{
    // The prefix of the source text that is given to the input of both arms.
    public string Prefix;
    // Whether the `return`/`throw` token by which the cut was made was found at all.
    public bool KeywordFound;
    // The human name of the found token: "return" or "throw".
    public string KeywordText;
    // The machine kind of the found token by the code parse (ReturnKeyword/ThrowKeyword).
    public string KeywordKind;
    // The offset in characters at which the cut happened.
    public int CutAt;
}

// The adapter of the probe: only the cutting of the text, the reference and the diagnostics.
public static class ProbeAdapter
{
    // Cuts the source text before the first token `return` or `throw`.
    // This is the main rule and it is the same for arm A and arm B.
    public static TextProbe TruncateBeforeFirstReturnOrThrow(string source)
    {
        // We parse the whole source text of the law to look for tokens and not strings.
        var root = CSharpSyntaxTree.ParseText(source).GetRoot();
        // We go over the tokens in the order of the text and look for the first return/throw keyword.
        foreach (var token in root.DescendantTokens())
        {
            // We take the kind of the token once in order to compare it twice.
            var kind = token.Kind();
            // Exactly two keywords interest us: return and throw.
            if (kind == SyntaxKind.ReturnKeyword || kind == SyntaxKind.ThrowKeyword)
            {
                // The point of the cut is the beginning of the span of the token itself, without its leading spaces.
                int cut = token.SpanStart;
                // We return the prefix and all marks of the cut for the readings.
                return new TextProbe
                {
                    // The prefix itself: everything that stands in the text before the keyword.
                    Prefix = source.Substring(0, cut),
                    // The keyword was found, so the cut was made by the rule and not by the end of the text.
                    KeywordFound = true,
                    // The human name of the token is its text in the source.
                    KeywordText = token.Text,
                    // The machine kind of the token for a comparison in the readings.
                    KeywordKind = kind.ToString(),
                    // The offset of the cut in characters.
                    CutAt = cut
                };
            }
        }
        // There is no keyword: we honestly return the whole text and mark this.
        return new TextProbe
        {
            // The prefix equals the whole text because there was nothing to cut by.
            Prefix = source,
            // We say directly that the rule did not fire.
            KeywordFound = false,
            // There is no name of the token.
            KeywordText = "не найдено",
            // There is no kind of the token either.
            KeywordKind = "не найдено",
            // The cut matched the end of the text.
            CutAt = source.Length
        };
    }

    // Obtains the reference by the kind of the node of the code parse: what stands first in the law,
    // a return statement or a throw statement. This value is not passed to the reader.
    public static string GoldFromSyntaxKind(string source)
    {
        // We parse the same source text of the law.
        var root = CSharpSyntaxTree.ParseText(source).GetRoot();
        // We go over the nodes in the order of the text.
        foreach (var node in root.DescendantNodes())
        {
            // The first return statement node means the reference RETURN.
            if (node is ReturnStatementSyntax) return "RETURN";
            // The first throw statement node means the reference THROW.
            if (node is ThrowStatementSyntax) return "THROW";
        }
        // Neither the one nor the other: this input has no reference.
        return "нет";
    }

    // Diagnostics for arm B: it cuts an already ready list of events before the first
    // RETURN or THROW event. It is needed to compare the two ways of getting
    // the probe and to see whether they diverge.
    public static List<string> TruncateEventsBeforeFirstReturnOrThrow(List<string> events)
    {
        // We gather here the events that stand before the first return/throw.
        var prefix = new List<string>();
        // We go over the list in its own order.
        foreach (var e in events)
        {
            // We have reached the answer: further on we take nothing into the probe.
            if (e == "RETURN" || e == "THROW") break;
            // An event before the answer: it is a part of the probe.
            prefix.Add(e);
        }
        // We return the prefix of the events.
        return prefix;
    }
}
