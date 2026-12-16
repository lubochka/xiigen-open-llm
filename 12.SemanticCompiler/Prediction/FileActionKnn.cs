// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace SemanticCompiler.Prediction;

using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// The receiver fact carried beside the frequency vector (work row Q18, the
// static-field channel).
//
// WHY THIS CHANNEL EXISTS. The labeler below already knows whether an unguarded
// member access goes to a field Roslyn marked static. A static field has no
// instance that could be empty, so such a file earns no "add a null check"
// lesson, while an access through an instance still does. The frequency vector,
// however, counts only the proportions of syntax kinds, and `Box.V` and `box.V`
// are the same kinds in the same proportions: both files reach the learner as
// one and the same input while their correct lessons differ. The learner then
// trains on contradictory examples and cannot separate them in principle.
//
// WHY A SEPARATE CHANNEL RATHER THAN A NEW FEATURE. This fact travels next to
// the vector, never inside it. No vector position, no position order, no way of
// counting the proportions, no cosine distance, no neighbour count and no
// tie-break is touched, so the measured family recognition of the recorded
// experiment keeps the distances it was measured on.
public enum FileActionReceiverFact
{
    // The row or the query was prepared by a caller that carries no channel.
    // The legacy training entry point records this, so a query then matches no
    // row, the whole memory stays the candidate set, and that entry point keeps
    // exactly the behaviour it had before this channel existed.
    NotComputed = 0,

    // No member access was classified at all: either a real null guard ended the
    // decision earlier, or the body has no member access to classify.
    NoMemberAccessClassified = 1,

    // Every classified access resolved to a field Roslyn marked static. There is
    // no instance to test for emptiness, so no null-check lesson is earned.
    ConfirmedStaticFieldOnly = 2,

    // At least one classified access is an instance member, a property, a method
    // or a name that did not resolve. Such a body still needs a null check.
    InstanceOrUnresolvedReceiver = 3
}

// One labelling decision and both halves it already computed: the action label
// that is written into trained memory, and the receiver fact that produced the
// null-check branch. They are returned together so that a caller cannot pair a
// label taken from one decision with a fact taken from another.
internal readonly record struct FileActionLesson(int Label, FileActionReceiverFact Receiver);

// Deterministically labels a C# file with the likely next edit action.
public static class ActionLabelGenerator
{
    // FIX-KHC transfer, plan 24-file-action-shared-parse.md, from KH-COST-01.
    // Source parsing lives HERE, with the labeler, and only here. Lesson
    // preparation calls this helper rather than the parser directly, keeping parsing
    // settings under one owner: a future settings change inside
    // the labeler cannot silently diverge from the lesson-preparation path.
    // Internal, not public: the only callers are in this assembly and
    // in the test project granted access by the visibility attribute.
    internal static SyntaxNode Parse(string csharpSource)
        => CSharpSyntaxTree.ParseText(csharpSource).GetRoot();

    public const int ADD_NULL_CHECK = 0;
    public const int ADD_LOOP = 1;
    public const int REFACTOR_EXTRACT = 2;
    public const int ADD_METHOD = 3;

    public static readonly string[] Labels = ["ADD_NULL_CHECK", "ADD_LOOP", "REFACTOR_EXTRACT", "ADD_METHOD"];

    // Assign the highest-priority deterministic action label for one source file.
    public static int Label(string csharpSource)
    {
        // FIX-KHC transfer, plan 24-file-action-shared-parse.md, from KH-COST-01.
        // The string path retains ITS OWN parse and the previous handling of empty text:
        // existing callers notice no difference. The rule body moved into the overload
        // below, which accepts an already-parsed tree.
        return Label(Parse(csharpSource));
    }

    // FIX-KHC transfer: the same labeling rule on an ALREADY-parsed tree.
    // Overload contract: an immutable tree of the same source is supplied with the
    // same parsing settings. The body neither reparses the text nor changes the tree.
    //
    // Internal rather than public, following the same accepted pattern as the neighbor
    // cache in this folder: the overload taking prepared input remains internal,
    // and its permanent check lives in the test project granted access to the assembly
    // through the internal-member visibility attribute. It must also remain nonpublic
    // because the correctness condition lives in the contract, not the signature: a vector
    // from an arbitrary subtree would be normalized against that subtree and yield a
    // plausible but incorrect training row, which external callers could not produce before the transfer.
    internal static int Label(SyntaxNode root)
    {
        // Static-field channel (work row Q18): the label is one half of the single
        // decision below, the receiver fact is the other. Delegating keeps exactly
        // one labelling algorithm, so a label read here can never disagree with the
        // fact read beside it, and no second diverging copy of the rules appears.
        return DescribeLesson(root).Label;
    }

    // Static-field channel (work row Q18): the one labelling decision, returning
    // BOTH halves it already knows. The label is unchanged in every branch; the
    // receiver fact is the distinguishing knowledge that used to be discarded here
    // because the caller had nowhere to put it. Nothing is recomputed for it: the
    // same single walk over the same single tree now reports what it saw.
    internal static FileActionLesson DescribeLesson(SyntaxNode root)
    {
        var methods = root.DescendantNodes().OfType<MethodDeclarationSyntax>().ToList();

        // Set when an unguarded body's accesses were all confirmed static fields.
        // Remembered rather than returned at once, because a later method of the
        // same file may still demand a null check and that answer wins.
        var sawConfirmedStaticFieldOnly = false;

        foreach (var method in methods)
        {
            if (method.Body is null)
                continue;

            // FIX-NG: a null literal or pattern match is considered evidence of a null
            // guard, EXCEPT for the specified exception below.
            // The previous condition treated every pattern match as a guard,
            // so an ordinary integer-value check also suppressed the suggestion and
            // produced an incorrect training label.
            var hasNullCondition = method.Body.DescendantNodes()
                .OfType<IfStatementSyntax>()
                .Any(statement => statement.Condition.DescendantNodesAndSelf()
                    .Any(node => node.Kind() == SyntaxKind.NullLiteralExpression ||
                        // A pattern match remains a guard unless it is
                        // a relational comparison on a parameter of plain integer type.
                        (node is IsPatternExpressionSyntax pattern &&
                         !IsNonNullableIntRelationalPattern(method, pattern))));
            // This body already has a null guard, so the null-check label is not chosen
            // and no member symbol needs to be resolved for it.
            if (hasNullCondition)
                continue;

            // One model for this already-parsed tree, created only if an access must be classified.
            SemanticModel? memberModel = null;
            // Stays false when every access is a confirmed static field, or when there is no access.
            var hasNonStaticMemberAccess = false;
            // Static-field channel (work row Q18): separates "all accesses were
            // confirmed static fields" from "there was nothing to classify". Both
            // keep the label, and only the first one is the distinguishing fact.
            var classifiedAnyMemberAccess = false;
            // Visit the body nodes and classify only the member accesses.
            foreach (var memberAccess in method.Body.DescendantNodes())
            {
                // Only a simple member access can carry the false static-field label.
                if (memberAccess.Kind() != SyntaxKind.SimpleMemberAccessExpression)
                    continue;

                // This body does have an access to classify, whatever it turns out to be.
                classifiedAnyMemberAccess = true;
                // Reuse the parsed tree. This does not parse the source text again.
                memberModel ??= BindingFor(root);
                // A confirmed static field has no instance to test for null, so it does not count.
                if (!IsConfirmedStaticField(memberModel, memberAccess))
                {
                    // One instance, property, method, or unknown access keeps the existing label.
                    hasNonStaticMemberAccess = true;
                    break;
                }
            }

            // Any remaining access still means the body needs a null check.
            if (hasNonStaticMemberAccess)
                // Static-field channel (work row Q18): the label is the previous one,
                // and the fact names why it was chosen — an instance, a property, a
                // method or an unresolved name was accessed without a guard.
                return new FileActionLesson(ADD_NULL_CHECK, FileActionReceiverFact.InstanceOrUnresolvedReceiver);

            // Static-field channel (work row Q18): this unguarded body did have
            // accesses and every one of them was a confirmed static field. That is
            // exactly the case the published labeler fix stopped mislabelling, and
            // exactly the fact the vector cannot express.
            if (classifiedAnyMemberAccess)
                sawConfirmedStaticFieldOnly = true;
        }

        // Static-field channel (work row Q18): no unguarded body demanded a null
        // check, so one fact describes this file for every remaining label branch.
        var receiverFact = sawConfirmedStaticFieldOnly
            ? FileActionReceiverFact.ConfirmedStaticFieldOnly
            : FileActionReceiverFact.NoMemberAccessClassified;

        foreach (var method in methods)
        {
            if (method.Body is null)
                continue;

            var hasCollection = method.ParameterList.Parameters.Any(parameter =>
                parameter.Type?.ToString().Contains("IEnumerable", StringComparison.Ordinal) == true ||
                parameter.Type?.ToString().Contains("[]", StringComparison.Ordinal) == true ||
                parameter.Type?.ToString().Contains("List<", StringComparison.Ordinal) == true);
            // FIX-NKU transfer, work row Q62 (the do-while lesson label).
            //
            // WHAT THIS CONDITION IS FOR. It asks whether the body ALREADY walks
            // something in a loop, and its only use is the branch below: a body that
            // takes a collection and has no loop earns the "add a loop" lesson. So
            // every loop statement the language has must be listed here, or a body
            // that does loop is taught the opposite of the truth.
            //
            // WHAT WAS WRONG. Only the three kinds below were listed. C# has a fourth
            // loop statement, the one whose condition sits at the END of the body, and
            // Roslyn gives it its own kind, so none of the three tests matched it: a
            // body that walked its array with that loop was read as having no loop at
            // all and was written into trained memory with the label "add a loop" —
            // a knowingly false training label, which the learner then memorized.
            //
            // WHAT WAS WRONG THE SECOND TIME, work row Q10 of the transfer queue.
            // Listing the four loop STATEMENTS is still not the same as listing every
            // loop KIND: the collection loop has two spellings, and Roslyn gives the
            // one that takes its variable apart in place its own kind. So the
            // collection-loop test matched only the plain spelling, and a body that
            // did walk its collection — with the loop written
            // `foreach (var (a, b) in items)` — was again read as having no loop and
            // again written into trained memory with the label "add a loop".
            //
            // WHAT IS NOT TOUCHED. Only the list of loop kinds grows. The feature
            // vector and its thirty target kinds, the receiver fact computed above,
            // the priority order of the remaining labels, the per-method pairing of
            // "takes a collection" with "has no loop", the neighbour count and the
            // distance all stay exactly as they were.
            var hasLoop = method.Body.DescendantNodes().Any(node =>
                node.Kind() == SyntaxKind.ForEachStatement ||
                node.Kind() == SyntaxKind.ForStatement ||
                // The pre-condition loop keeps its place; the new kind is added after it.
                node.Kind() == SyntaxKind.WhileStatement ||
                // The post-condition loop, written `do { ... } while (...)`: a real
                // existing loop, so a body holding one earns no "add a loop" lesson.
                node.Kind() == SyntaxKind.DoStatement ||
                // The second spelling of the collection loop, which takes the element
                // apart in place: `foreach (var (a, b) in items)`. It walks the
                // collection exactly like the plain spelling above, so a body holding
                // one earns no "add a loop" lesson either.
                node.Kind() == SyntaxKind.ForEachVariableStatement);
            if (hasCollection && !hasLoop)
                // The loop lesson keeps its previous priority; only the fact is added.
                return new FileActionLesson(ADD_LOOP, receiverFact);
        }

        foreach (var method in methods)
        {
            if (method.Body is null)
                continue;

            var distinctStatementKinds = method.Body.DescendantNodes()
                .Select(node => node.Kind().ToString())
                .Where(kind => kind.EndsWith("Statement", StringComparison.Ordinal))
                .Distinct()
                .Count();
            if (distinctStatementKinds > 6)
                // The extract lesson keeps its previous priority; only the fact is added.
                return new FileActionLesson(REFACTOR_EXTRACT, receiverFact);
        }

        // The residual lesson, unchanged. For a confirmed static field this is the
        // branch the published labeler fix sends the file to, and the fact beside it
        // is what lets the learner tell it apart from an instance access.
        return new FileActionLesson(ADD_METHOD, receiverFact);
    }

    // FIX-NG: recognizes exactly one specified pattern: a relational comparison
    // on a parameter of plain integer type, which is not a null
    // guard. Such a comparison succeeds even with a null receiver:
    // with `n = 1, x = null`, `n is >0` holds while `x.Length` fails.
    // The parameter type spelling is checked, not the semantic model: name
    // resolution, shadowing, the System.Int32 alias, local variables, compound
    // `and/or/not` patterns, and interprocedural null analysis are outside this scope.
    private static bool IsNonNullableIntRelationalPattern(
        MethodDeclarationSyntax method,
        IsPatternExpressionSyntax pattern)
    {
        // The exception applies only to a relational comparison on a simple name:
        // a type pattern and every other form remain a null guard.
        if (pattern.Pattern is not RelationalPatternSyntax ||
            pattern.Expression is not IdentifierNameSyntax identifier)
            return false;
        // The pattern name must match a parameter whose type is written as plain int:
        // for nullable `int?`, the pattern really does exclude null,
        // so such a parameter does not fall under the exception.
        return method.ParameterList.Parameters.Any(parameter =>
            parameter.Identifier.ValueText == identifier.Identifier.ValueText &&
            parameter.Type is PredefinedTypeSyntax predefined &&
            // RawKind is compared directly: this file does not import the namespace
            // containing the IsKind extension for SyntaxToken.
            predefined.Keyword.RawKind == (int)SyntaxKind.IntKeyword);
    }

    // One semantic model per parsed tree. The tree is held weakly, so the model
    // lives only while that tree is still in use and a second label does not parse again.
    private static readonly ConditionalWeakTable<SyntaxTree, SemanticModel> MemberAccessBinding = new();

    // Build the symbol model for the tree Label already parsed.
    private static SemanticModel BindingFor(SyntaxNode root)
    {
        // The key is the existing tree, not a newly parsed copy of the source text.
        return MemberAccessBinding.GetValue(root.SyntaxTree, static tree =>
        {
            // This compilation answers symbol questions only. Nothing is emitted.
            var compilation = CSharpCompilation.Create(
                // Local name for the binding used by this label decision.
                "ActionLabelStaticFieldBinding",
                // The same tree the caller already parsed.
                [tree],
                // Core library, so a known instance member such as string.Length can resolve.
                // A static field declared in this source is resolved from the same tree.
                [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)],
                // A library is enough; the source is not run.
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            // Later queries ask only about the member-access nodes this decision visits.
            return compilation.GetSemanticModel(tree);
        });
    }

    // True only for a field Roslyn has resolved and marked static.
    // A capital letter, a missing symbol, an instance field, a property, or a method stays false.
    private static bool IsConfirmedStaticField(SemanticModel model, SyntaxNode memberAccess)
    {
        // Null means the name did not resolve. An unresolved name is not a static field.
        var symbol = model.GetSymbolInfo(memberAccess).Symbol;
        // The field test rejects properties and methods even when those members are static.
        return symbol is IFieldSymbol field && field.IsStatic;
    }

    // Build the normalized SyntaxKind frequency vector used by FileActionKnnPredictor.
    public static float[] FeatureVector(string csharpSource)
    {
        // FIX-KHC transfer: the string path retains its own parse and delegates.
        return FeatureVector(Parse(csharpSource));
    }

    // FIX-KHC transfer: the same feature vector on an ALREADY-parsed tree.
    // The overload contract is the same: a tree of the same source, without reparsing.
    // Internal for the same reason as the labeling overload above.
    internal static float[] FeatureVector(SyntaxNode root)
    {
        var nodes = root.DescendantNodes().ToArray();
        if (nodes.Length == 0)
            return new float[TargetKinds.Length];

        var counts = new float[TargetKinds.Length];
        for (var index = 0; index < TargetKinds.Length; index++)
            counts[index] = nodes.Count(node => node.Kind() == TargetKinds[index]) / (float)nodes.Length;

        return counts;
    }

    private static readonly SyntaxKind[] TargetKinds =
    [
        SyntaxKind.IfStatement, SyntaxKind.ElseClause,
        SyntaxKind.ForStatement, SyntaxKind.ForEachStatement,
        SyntaxKind.WhileStatement, SyntaxKind.ReturnStatement,
        SyntaxKind.ThrowStatement, SyntaxKind.TryStatement,
        SyntaxKind.InvocationExpression, SyntaxKind.SimpleMemberAccessExpression,
        SyntaxKind.SimpleAssignmentExpression, SyntaxKind.NullLiteralExpression,
        SyntaxKind.IsPatternExpression, SyntaxKind.LocalDeclarationStatement,
        SyntaxKind.ObjectCreationExpression, SyntaxKind.AwaitExpression,
        SyntaxKind.ParenthesizedLambdaExpression, SyntaxKind.ConditionalExpression,
        SyntaxKind.MethodDeclaration, SyntaxKind.PropertyDeclaration,
        SyntaxKind.ClassDeclaration, SyntaxKind.InterfaceDeclaration,
        SyntaxKind.Parameter, SyntaxKind.Argument,
        SyntaxKind.BitwiseAndExpression, SyntaxKind.LogicalAndExpression,
        SyntaxKind.LogicalOrExpression, SyntaxKind.NotEqualsExpression,
        SyntaxKind.EqualsExpression, SyntaxKind.GenericName
    ];
}

// KNN predictor over file-level AST action vectors.
public sealed class FileActionKnnPredictor
{
    private readonly List<(float[] Features, int Label)> _train = [];
    // Static-field channel (work row Q18): the receiver fact of every trained row,
    // held BESIDE the vector-and-label pair instead of inside it. Position i of
    // this list always describes row i above. Both are emptied and filled in the
    // same two places below and nowhere else, so they cannot drift apart. The pair
    // itself keeps its exact previous shape, which is also what the permanent
    // preservation check of the recorded experiment reads out of this memory.
    private readonly List<FileActionReceiverFact> _receiverFacts = [];
    private readonly int _k;

    // Reported when a reader is asked for an answer before any lesson was stored.
    public const string NotTrainedErrorCode = "FILE_ACTION_MEMORY_NOT_TRAINED";
    // Reported when the two aligned stores disagree, which must never happen.
    public const string MisalignedChannelErrorCode = "FILE_ACTION_CHANNEL_MISALIGNED";

    public FileActionKnnPredictor(int k = 3)
    {
        _k = k;
    }

    // Replace all file-action examples with the caller-provided training set.
    public void Train(IReadOnlyList<(float[] Features, int Label)> examples)
    {
        _train.Clear();
        _train.AddRange(examples);
        // Static-field channel (work row Q18): this entry point carries no channel,
        // so each row is recorded as "not computed" rather than given a guessed
        // fact. A query then matches no row, the candidate set stays the whole
        // memory, and this entry point answers exactly as it did before.
        _receiverFacts.Clear();
        for (var index = 0; index < examples.Count; index++)
            _receiverFacts.Add(FileActionReceiverFact.NotComputed);
    }

    // Static-field channel (work row Q18): replace all examples, each row carrying
    // the receiver fact its own labelling decision produced. This is the training
    // entry point an ordinary caller uses now, so the distinguishing fact survives
    // the border between the labeler and the trained memory. The lesson itself is
    // unchanged: the same vector, the same label, the same replace-all update.
    public OperationResult<int> TrainWithReceiverFacts(
        IReadOnlyList<(float[] Features, int Label, FileActionReceiverFact Receiver)> examples)
    {
        // An empty batch would wipe memory that may still be answering queries, so
        // it is refused instead of silently emptying the table.
        if (examples.Count == 0)
            return OperationResult<int>.Fail(
                "At least one file-action training example is required.",
                "EMPTY_FILE_ACTION_TRAINING_SET");

        // Both stores are emptied together, so a half-replaced memory cannot exist.
        _train.Clear();
        _receiverFacts.Clear();
        foreach (var example in examples)
        {
            // The pair keeps its previous shape: vector first, label second.
            _train.Add((example.Features, example.Label));
            // The fact is appended in the same step, at the same position.
            _receiverFacts.Add(example.Receiver);
        }

        // The number of lessons actually stored, for the caller to check.
        return OperationResult<int>.Ok(_train.Count);
    }

    // Predict the nearest voted action label for one feature vector.
    public int Predict(float[] query)
    {
        if (_train.Count == 0)
            return ActionLabelGenerator.ADD_METHOD;

        // Static-field channel (work row Q18): no channel is supplied here, so every
        // trained row stays a candidate and the vote below is the previous one.
        return Vote(query, AllRowIndices());
    }

    // Static-field channel (work row Q18): the same vote, but the candidate rows are
    // first narrowed to those carrying the query's own receiver fact. This is the one
    // place where the two colliding sources part: their vectors are equal to the last
    // bit, so no distance, neighbour count or tie-break could ever separate them,
    // while their facts differ. Narrowing the candidates is the smallest change that
    // reaches the collision; nothing inside the vote itself is altered.
    public OperationResult<int> PredictWithReceiverFact(float[] query, FileActionReceiverFact receiver)
    {
        // Nothing was stored yet: this is an explicit refusal, not a default answer.
        if (_train.Count == 0)
            return OperationResult<int>.Fail(
                "File-action memory holds no lessons yet.", NotTrainedErrorCode);

        // The two aligned stores must have equal length. If a future change broke
        // that, a wrong answer would look perfectly normal, so it is refused instead.
        if (_receiverFacts.Count != _train.Count)
            return OperationResult<int>.Fail(
                "The receiver-fact store and the lesson store have different lengths.",
                MisalignedChannelErrorCode);

        // Rows whose fact equals the query's fact, collected in training order.
        var candidates = new List<int>();
        for (var index = 0; index < _train.Count; index++)
        {
            // Only an exact match is a candidate: a different fact is a different case.
            if (_receiverFacts[index] == receiver)
                candidates.Add(index);
        }

        // No stored row carries this fact, so the channel says nothing about this
        // query. The whole memory is used and the answer equals the previous one.
        if (candidates.Count == 0)
            candidates = AllRowIndices();

        return OperationResult<int>.Ok(Vote(query, candidates));
    }

    // The single vote shared by both readers, so they cannot drift apart: the same
    // cosine ordering, the same neighbour count, the same majority and the same
    // tie-break on the smaller label number. Candidate positions arrive in ascending
    // training order and the ordering is stable, so rows at an equal distance keep
    // the same order among themselves that they had before this channel existed.
    private int Vote(float[] query, List<int> candidates)
    {
        return candidates
            .OrderBy(index => CosineDistance(query, _train[index].Features))
            .Take(_k)
            .GroupBy(index => _train[index].Label)
            .OrderByDescending(group => group.Count())
            .ThenBy(group => group.Key)
            .First()
            .Key;
    }

    // Every stored row, in training order: the unrestricted candidate set.
    private List<int> AllRowIndices()
    {
        // Sized once, so the unrestricted path adds no repeated growth.
        var indices = new List<int>(_train.Count);
        // Ascending order is what keeps the stable ordering identical to before.
        for (var index = 0; index < _train.Count; index++)
            indices.Add(index);

        return indices;
    }

    // Cosine distance for normalized syntax-kind vectors.
    private static double CosineDistance(float[] a, float[] b)
    {
        double dot = 0;
        double leftNorm = 0;
        double rightNorm = 0;
        var length = Math.Min(a.Length, b.Length);
        for (var index = 0; index < length; index++)
        {
            dot += a[index] * b[index];
            leftNorm += a[index] * a[index];
            rightNorm += b[index] * b[index];
        }

        var denominator = Math.Sqrt(leftNorm) * Math.Sqrt(rightNorm);
        return denominator < 1e-9 ? 1.0 : 1.0 - dot / denominator;
    }

    public int TrainingSize => _train.Count;

    public int TrainingCount => _train.Count;
}
