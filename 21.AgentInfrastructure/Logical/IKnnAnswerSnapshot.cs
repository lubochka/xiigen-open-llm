// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// ANSWER ownership contract for the trainable nearest-neighbor block
// (task R2 of repair plan 102, late audit of October 29).
//
// Why this is needed, in plain terms. The nearest-neighbor block memorizes lessons and
// then returns the saved answer of the nearest lesson. It already copies lesson descriptions
// (conditions, domain tags, evidence references) into its own storage, but the
// ANSWER itself was stored and returned using the same reference supplied by
// the caller before this change. If the answer was mutable, such as a route answer with a list
// of steps, its recipient could modify that object and thereby silently
// rewrite trained memory. Asking the same question again returned a
// corrupted answer, despite no training between those reads.
//
// What this contract does. It answers exactly one question: who owns
// the answer value. The policy is applied twice: when admitting a lesson into memory
// (ForStorage) and whenever an answer is returned externally (ForRead). The caller
// and memory then share no mutable object.
//
// This is an ownership mechanism, not a separate trainable unit: it learns nothing,
// selects nothing, and does not participate in neighbor search.
//
// Why the interface is public rather than internal. It belongs to the public training
// path: a training-method overload accepts it, and external
// domain projects implement it for their mutable answer types. "Supporting" here
// means auxiliary in purpose, not a C# access level.
//
// Policy-selection rules.
// 1. For known immutable types (strings, enums, primitive numeric
//    types, and several known value types), an identity policy suffices:
//    no copy is needed because external code cannot corrupt such a value.
// 2. Mutable types require an explicit typed implementation of this contract
//    that creates a new top-level object AND copies nested collections.
// 3. An arbitrary reference type must not silently be treated as immutable. The built-in
//    policy for known immutable types produces a clear refusal for such a type
//    with a named code rather than silently accepting an external reference.
// 4. Universal cloning through JSON serialization is forbidden as an
//    implicit default: it loses types, references, and behavior while appearing to provide
//    safety at no cost.
// 5. A default policy is selected ONLY for explicitly supported
//    immutable types. Every other answer type receives a named refusal,
//    which must occur before memory is built and before a
//    trained block is returned externally. Shared-access mode remains available, but
//    the caller must name it: it is never selected silently, because
//    silent sharing is externally indistinguishable from genuine ownership.
// 6. A model checkpoint serializes DATA and SCHEMA; the type's owner selects
//    the ownership policy during loading. A policy wrapping a copy
//    function stores executable behavior and is not portable state;
//    the model manifest calls it "custom" precisely so that
//    it cannot be mistaken for saved state. The ordinary nearest-neighbor
//    block currently has no checkpoint, and this rule is recorded
//    in advance so that a future checkpoint does not try to serialize
//    the copy function instead of data and schema.

namespace AgentInfrastructure.Logical;

using AgentInfrastructure;

// Answer-value ownership contract for the trainable nearest-neighbor block.
// Two operations: take a value into memory's ownership and return a value externally.
public interface IKnnAnswerSnapshot<TOutput>
{
    // Return a value owned exclusively by memory: after training, the caller
    // must not be able to modify the stored answer.
    OperationResult<TOutput> ForStorage(TOutput value);

    // Return a value for external delivery: the answer recipient must not be able
    // to modify what remains stored in memory.
    OperationResult<TOutput> ForRead(TOutput ownedValue);
}

// Identity policy for known immutable answers: no unnecessary copies.
// For any other type, it refuses rather than pretending to own the value.
public sealed class KnownImmutableKnnAnswerSnapshot<TOutput> : IKnnAnswerSnapshot<TOutput>
{
    // Refusal is defined once and identically for admission and return.
    private static OperationResult<TOutput> Refuse()
    {
        // The message names the type directly so the caller immediately
        // sees which answer needs its own typed policy.
        return OperationResult<TOutput>.Fail(
            $"Answer type '{typeof(TOutput).FullName}' is not a known-immutable type, so this unit cannot own its answers. Supply an explicit IKnnAnswerSnapshot<{typeof(TOutput).Name}> implementation that copies the top-level object and its nested collections.",
            "KNN_ANSWER_SNAPSHOT_POLICY_REQUIRED");
    }

    // Admitting a lesson into memory: store the immutable value unchanged.
    public OperationResult<TOutput> ForStorage(TOutput value)
    {
        // An unknown mutable type stops training with a clear refusal.
        if (!KnnAnswerSnapshot.IsKnownImmutable(typeof(TOutput)))
            return Refuse();

        // Return a known immutable value as the same object: no copy is needed.
        return OperationResult<TOutput>.Ok(value);
    }

    // Returning an answer externally: return the immutable value unchanged.
    public OperationResult<TOutput> ForRead(TOutput ownedValue)
    {
        // The same refusal applies on return, so the read path is no weaker.
        if (!KnnAnswerSnapshot.IsKnownImmutable(typeof(TOutput)))
            return Refuse();

        // External code cannot corrupt a string or number, so no copy is created.
        return OperationResult<TOutput>.Ok(ownedValue);
    }
}

// "Declared shared ownership" policy: memory and caller share one
// reference, explicitly recorded rather than implied. It applies only
// when the caller supplied no policy and the answer type is not
// known to be immutable. Such a block does NOT claim answer ownership.
public sealed class DeclaredSharedKnnAnswerSnapshot<TOutput> : IKnnAnswerSnapshot<TOutput>
{
    // Admitting a lesson into memory: store the reference unchanged, without claiming ownership.
    public OperationResult<TOutput> ForStorage(TOutput value)
    {
        // No copy and no ownership promise: the model manifest names this state.
        return OperationResult<TOutput>.Ok(value);
    }

    // Returning an answer externally: the same reference, still without claiming ownership.
    public OperationResult<TOutput> ForRead(TOutput ownedValue)
    {
        // No copy and no ownership promise: the model manifest names this state.
        return OperationResult<TOutput>.Ok(ownedValue);
    }
}

// Policy wrapping a caller-supplied copy function. Domain projects need it
// when their mutable answer type already knows how to copy itself:
// the copy function remains typed and explicit; there is no universal
// cloning here.
public sealed class DelegatingKnnAnswerSnapshot<TOutput> : IKnnAnswerSnapshot<TOutput>
{
    // Function that creates an independent copy of the answer value.
    private readonly Func<TOutput, TOutput> _copy;

    // Construct the policy around one copy function.
    public DelegatingKnnAnswerSnapshot(Func<TOutput, TOutput> copy)
    {
        // A missing copy function is a policy-construction error, not an answer error.
        _copy = copy ?? throw new ArgumentNullException(nameof(copy));
    }

    // Admitting a lesson into memory: memory receives its own copy of the value.
    public OperationResult<TOutput> ForStorage(TOutput value)
    {
        // The supplied function creates the copy, returned in the shared envelope.
        return Copy(value);
    }

    // Returning an answer externally: return a separate copy, not the memory itself.
    public OperationResult<TOutput> ForRead(TOutput ownedValue)
    {
        // The same function creates the copy, so both paths are equally reliable.
        return Copy(ownedValue);
    }

    // The single place where the supplied copy function is called and checked.
    private OperationResult<TOutput> Copy(TOutput value)
    {
        // Failure of the user-supplied copy function stays inside the envelope.
        try
        {
            // Create an independent copy of the answer value.
            return OperationResult<TOutput>.Ok(_copy(value));
        }
        catch (Exception ex)
        {
            // Clear named refusal instead of throwing an exception outward.
            return OperationResult<TOutput>.Fail(ex.Message, "KNN_ANSWER_SNAPSHOT_COPY_FAILED");
        }
    }
}

// Answer-ownership policy construction and the single place that decides which
// answer types are considered known immutable.
public static class KnnAnswerSnapshot
{
    // Name of the state "memory owns the answer because it is immutable."
    public const string KnownImmutableKind = "known-immutable";

    // Name of the state "answer ownership is declared shared and not claimed by memory."
    public const string DeclaredSharedKind = "declared-shared";

    // Name of the state "the caller supplied its own typed policy."
    public const string CustomKind = "custom";

    // Closed list of value types that external code cannot corrupt.
    // The list is deliberately closed: guessing about arbitrary types is forbidden here.
    private static readonly HashSet<Type> KnownImmutableValueTypes =
    [
        typeof(decimal),
        typeof(Guid),
        typeof(DateTime),
        typeof(DateTimeOffset),
        typeof(DateOnly),
        typeof(TimeOnly),
        typeof(TimeSpan)
    ];

    // Identity policy for a known immutable answer.
    public static IKnnAnswerSnapshot<TOutput> KnownImmutable<TOutput>()
    {
        // The policy has no separate state, so create a new instance.
        return new KnownImmutableKnnAnswerSnapshot<TOutput>();
    }

    // Policy with explicitly declared shared answer ownership.
    public static IKnnAnswerSnapshot<TOutput> DeclaredShared<TOutput>()
    {
        // The policy has no separate state, so create a new instance.
        return new DeclaredSharedKnnAnswerSnapshot<TOutput>();
    }

    // Policy wrapping a caller-supplied copy function.
    public static IKnnAnswerSnapshot<TOutput> FromCopy<TOutput>(Func<TOutput, TOutput> copy)
    {
        // Validation of the function itself lives inside the policy; this only constructs it.
        return new DelegatingKnnAnswerSnapshot<TOutput>(copy);
    }

    // Default policy when the caller supplies none.
    // Return the decision in the shared envelope rather than a ready policy: for
    // an unsupported answer type, NO default policy EXISTS, and the caller
    // must see that as a named refusal rather than
    // silently substituted shared access.
    public static OperationResult<IKnnAnswerSnapshot<TOutput>> ResolveDefault<TOutput>()
    {
        // Known immutable answer: memory owns it without making a single copy.
        if (IsKnownImmutable(typeof(TOutput)))
            return OperationResult<IKnnAnswerSnapshot<TOutput>>.Ok(KnownImmutable<TOutput>());

        // Every other answer type is stopped here. The previous behavior silently
        // selected shared access: memory and caller retained
        // one reference, allowing the answer recipient to rewrite trained memory
        // without teaching it anything. The message names the answer type and both valid
        // options so the caller is not left at a dead end: a typed
        // copy owner or explicitly declared shared access, which does not
        // count as ownership.
        return OperationResult<IKnnAnswerSnapshot<TOutput>>.Fail(
            $"Answer type '{typeof(TOutput).FullName}' is not a supported immutable answer type, so the default overload cannot own its answers. Call the overload that takes an explicit IKnnAnswerSnapshot<{typeof(TOutput).Name}>: use KnnAnswerSnapshot.FromCopy for a typed copy owner that also copies nested collections, or KnnAnswerSnapshot.DeclaredShared to state shared access explicitly (declared shared access is not ownership).",
            "KNN_ANSWER_SNAPSHOT_DEFAULT_POLICY_REQUIRED");
    }

    // Policy-state name for the trained-model manifest.
    public static string DescribeKind<TOutput>(IKnnAnswerSnapshot<TOutput> snapshot)
    {
        // Built-in identity policy for immutable answers.
        if (snapshot is KnownImmutableKnnAnswerSnapshot<TOutput>)
            return KnownImmutableKind;

        // Built-in policy with explicitly declared shared ownership.
        if (snapshot is DeclaredSharedKnnAnswerSnapshot<TOutput>)
            return DeclaredSharedKind;

        // Any caller-supplied typed policy.
        return CustomKind;
    }

    // The single decision on whether values of this type may be returned externally
    // without copying. "Yes" comes only from the closed list, never from a guess.
    public static bool IsKnownImmutable(Type type)
    {
        // Without a type, no decision can be made, so the answer is conservative.
        if (type is null)
            return false;

        // Strings are immutable by runtime design.
        if (type == typeof(string))
            return true;

        // An enum is a value; it cannot be modified through a received reference.
        if (type.IsEnum)
            return true;

        // Runtime primitive types: integers, floating-point numbers, Boolean, character.
        if (type.IsPrimitive)
            return true;

        // Several known value types from the closed list above.
        if (KnownImmutableValueTypes.Contains(type))
            return true;

        // A nullable wrapper is exactly as immutable as its contents.
        var underlying = Nullable.GetUnderlyingType(type);
        if (underlying is not null)
            return IsKnownImmutable(underlying);

        // Everything else is an arbitrary type and must not silently be considered immutable.
        return false;
    }
}
