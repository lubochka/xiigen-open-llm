// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// SPDX-License-Identifier: AGPL-3.0-only
//
// The adapter of the typed set of results is the ONLY new logic
// of the ninety-fourth experiment. It neither replaces nor repeats the product code.
//
// What it does in human terms. The product trainable unit of nearest neighbours
// remembers lessons "question → answer" and then answers with the saved answer
// of the nearest lesson. In the assigned experiment the answer of a lesson is a SET
// of typed references to skills: the request "review and test" requires two skills,
// the request "review only" requires one, the request "nothing" requires none. The adapter decides
// exactly one question: what a lesson puts into the memory as its answer.
//
//   Arm A: only the first reference of the set. This is a deliberate experimental
//            restriction and not a found defect of the product.
//   Arm B: the whole set ordered by a stable identifier.
//
// The adapter does not touch the neighbour search at all: the vector of a lesson is built from the training
// text and the features of the lesson and does NOT depend on the answer
// (21.AgentInfrastructure/Logical/KnnLogicalUnit.cs, lines 454-488: the function
// Vectorize accepts the text and the features, the answer is not passed into it).
//
// The second duty of the adapter is the delivery: every reference of the given answer
// calls the safe function of a node registered in advance, and it appends
// its identifier to the journal. The journal is the observed number of the nodes actually
// called, their identifiers and types.

namespace P9401Experiment;

// A typed reference to one result of a lesson: a stable identifier and a type.
public sealed record OutputRef(string OutputId, string Kind);

// The answer of a lesson as a whole. An empty set is represented by an EMPTY ARRAY and never
// by the value null: the card requires "explicit empty, not null".
public sealed record TypedResultSet(OutputRef[] Refs);

// The policy of storing the answer of a lesson is that very one differing factor.
public enum StorageArm
{
    // Arm A: only the first reference of the set gets into the memory.
    FirstRefOnly = 0,

    // Arm B: the whole set ordered by the identifier gets into the memory.
    FullOrderedSet = 1
}

// The storage adapter: it turns the full set of references of a lesson into the answer
// that the arm puts into the memory of the product unit.
public static class TypedResultSetStorage
{
    // One input, two independent behaviours; there are no other differences between the arms.
    public static TypedResultSet ForArm(StorageArm arm, OutputRef[] fullSet)
    {
        // An absent set is an error of the setup of the experiment and not an empty answer.
        if (fullSet is null)
            throw new ArgumentNullException(nameof(fullSet), "Набор ссылок урока обязателен.");

        // An empty set stays explicitly empty in BOTH arms: this is the edge of the panel.
        if (fullSet.Length == 0)
            return new TypedResultSet(Array.Empty<OutputRef>());

        // Arm A deliberately loses the cardinality of the set: one first reference stays.
        if (arm == StorageArm.FirstRefOnly)
            return new TypedResultSet(new[] { fullSet[0] });

        // Arm B keeps the whole set; the order goes by the stable identifier,
        // the comparison is bytewise so that the order does not depend on the language of the environment.
        var ordered = fullSet
            .OrderBy(reference => reference.OutputId, StringComparer.Ordinal)
            .ToArray();

        return new TypedResultSet(ordered);
    }

    // A copy of the answer value for the ownership policy of the product unit.
    // BOTH the top-level record AND the nested array are copied: exactly this is required by
    // the product contract of owning the answer
    // (21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs, line 36:
    // "creates a new top-level object AND copies the nested collections").
    // A single `with { }` would NOT BE ENOUGH here: it would leave the same array.
    public static TypedResultSet Copy(TypedResultSet value)
    {
        // An absent answer value is an error of the setup and not an empty answer.
        if (value is null)
            throw new ArgumentNullException(nameof(value), "Значение ответа обязательно.");

        // The array of references is rebuilt anew; the references themselves are immutable by type.
        return new TypedResultSet(value.Refs is null
            ? Array.Empty<OutputRef>()
            : value.Refs.ToArray());
    }
}

// The record of one actual call of a node.
public sealed record NodeCall(string OutputId, string Kind, string NodeResult);

// The registry of safe node functions and the journal of the actual calls.
// Every registered function only appends its identifier to the
// journal: the experiment has no external actions.
public sealed class NodeRegistry
{
    // The registered nodes by the identifier of the reference.
    private readonly Dictionary<string, Func<OutputRef, string>> _nodes = new(StringComparer.Ordinal);

    // The journal of the nodes actually called in the order of the calls.
    private readonly List<NodeCall> _journal = new();

    // The references for which no registered node was found: superfluous outputs.
    private readonly List<OutputRef> _unregistered = new();

    // The journal of the actual node calls.
    public IReadOnlyList<NodeCall> Journal => _journal;

    // The references without a registered node.
    public IReadOnlyList<OutputRef> Unregistered => _unregistered;

    // Register a safe node function for one identifier.
    public void Register(string outputId)
    {
        // The function of the node only appends the identifier and returns a mark.
        _nodes[outputId] = reference =>
        {
            // The mark is returned by the node and not substituted by the reference answer.
            return "узел " + reference.OutputId + " выполнен";
        };
    }

    // Deliver the whole set of references of one answer to the corresponding nodes.
    // The number of the nodes of this answer actually called is returned.
    public int Deliver(TypedResultSet answer)
    {
        // An absent answer is an error, an empty answer is zero calls.
        if (answer is null)
            throw new ArgumentNullException(nameof(answer), "Ответ обязателен.");

        // An empty set must be an array of zero length and not the value null.
        if (answer.Refs is null)
            throw new InvalidOperationException("Пустой набор превратился в null: нарушен край панели.");

        // The counter of the calls of exactly this answer.
        var calls = 0;

        // Every reference of the answer is delivered to its node in the order of the set.
        foreach (var reference in answer.Refs)
        {
            // A reference without a registered node is recorded as a superfluous output.
            if (!_nodes.TryGetValue(reference.OutputId, out var node))
            {
                _unregistered.Add(reference);
                continue;
            }

            // The real call of the registered function of the node.
            var nodeResult = node(reference);

            // The actual call gets into the journal together with the type of the reference.
            _journal.Add(new NodeCall(reference.OutputId, reference.Kind, nodeResult));
            calls++;
        }

        return calls;
    }
}

// A trivial deterministic rule for checking the devaluation of the result.
// This is NOT a part of the measured mechanism and NOT an arm of the experiment: the rule is needed to
// show honestly whether the same score is reachable without any training.
public static class TrivialKeywordRule
{
    // A rule of two keywords: the word is there, so the reference to the skill is there.
    public static TypedResultSet Answer(string text)
    {
        // The accumulator of references in the order of the identifier.
        var refs = new List<OutputRef>();

        // The word review gives a reference to the skill review.
        if (text.Contains("review", StringComparison.Ordinal))
            refs.Add(new OutputRef("review", "skill"));

        // The word test gives a reference to the skill test.
        if (text.Contains("test", StringComparison.Ordinal))
            refs.Add(new OutputRef("test", "skill"));

        // The order is the same as in arm B so that the comparison is honest.
        return new TypedResultSet(refs
            .OrderBy(reference => reference.OutputId, StringComparer.Ordinal)
            .ToArray());
    }
}
