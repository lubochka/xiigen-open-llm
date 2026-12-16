// The only difference of arm B: the feature "error/repair" by the real nodes
// of the syntax tree instead of a search for a substring.
//
// The origin and the boundary of copying:
//   the source of rule A is 22.AgentAlgorithms/Context/PredicateDatasetRouter.cs,
//   the method AutoLabel, lines 62-64 (the condition of bit number 3) and the method
//   NeedsNullCheck, lines 76-82;
//   copied line by line: NOT A SINGLE line of a product algorithm;
//   instead of a copy arm B calls the same product AutoLabel and replaces in
//   the received vector exactly one bit number 3 by the result of the function below;
//   deliberately NOT carried over: the five other bits, the condition NeedsNullCheck and
//   any other part of the product markup: they are the same in the arms and are taken
//   from the product without changes.
//
// The criterion itself is set by the description of the set E22-CODE (line 43): the presence of a node
// ThrowStatementSyntax or CatchClauseSyntax among the real nodes of the tree. The text
// of a string literal and the text of a comment are not such nodes. The criterion
// is deliberately NOT extended to other ways to detect an error: neither to
// ThrowExpressionSyntax nor to null checks nor to anything else.

using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace P3401Experiment;

// A detailed record of one decision of the criterion, so that the raw data show
// not only what it answered but also why.
public sealed record AstBugFixDecision(
    bool Value,
    int ThrowStatementNodes,
    int CatchClauseNodes,
    int TotalNodes);

public static class P3401AstBugFixCriterion
{
    // Parses a text as C# code and answers: whether there is a real throw
    // statement or a real catch block in the tree.
    public static AstBugFixDecision Decide(string source)
    {
        // The parse of a text into a syntax tree: string literals and
        // comments stay literals and comments, they will not become nodes.
        var root = CSharpSyntaxTree.ParseText(source).GetRoot();

        // All nodes of the tree are counted once, then the two assigned kinds
        // of nodes are counted separately.
        var nodes = root.DescendantNodes().ToArray();
        var throwNodes = nodes.Count(node => node is ThrowStatementSyntax);
        var catchNodes = nodes.Count(node => node is CatchClauseSyntax);

        // The feature is true when at least one node of either of the two
        // assigned kinds occurred.
        return new AstBugFixDecision(
            Value: throwNodes > 0 || catchNodes > 0,
            ThrowStatementNodes: throwNodes,
            CatchClauseNodes: catchNodes,
            TotalNodes: nodes.Length);
    }
}
