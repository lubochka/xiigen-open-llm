// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

// Server-side table of identifiers for LIVE parameter objects.
//
// WHY THE PRODUCT NEEDS IT. The live-weight mutation boundary must distinguish one actual set
// of weights from another. Contents cannot identify them: two recipients captured from the same
// checkpoint file have identical frozen-reference contents and
// identical binding key names, but mutate DIFFERENT objects in memory. If the boundary checks
// contents alone, the holder of a capability issued for one project can substitute
// another project's overlay, silently directing the lesson to the wrong weights.
//
// WHAT THIS TABLE DOES. It gives the same parameter OBJECT the same
// identifier, and different objects different identifiers. An identifier is issued once and never changes,
// so capturing the same object again yields the same string, preserving legitimate
// continued training of a single project.
//
// WHY NOT THE OBJECT HASH CODE. `RuntimeHelpers.GetHashCode` is unsuitable as an identifier:
// it is 32-bit and CAN COLLIDE for different objects. A shared hash code for two distinct overlays
// would reopen exactly the hole this table closes, so the table maintains its own counter,
// which is collision-free by construction.
//
// WHY A WEAK REFERENCE. `ConditionalWeakTable` holds the key weakly:
// when the model and its parameters are no longer needed, the garbage collector reclaims them together
// with the table entry. A long run loading many models therefore does not accumulate a leak.
//
// WHAT THIS TABLE DOES NOT COVER; no claim is made otherwise. It identifies objects within
// ONE process. After a process restart, the objects and their identifiers are different:
// this identifies the weights actually being mutated here and now, not a "project identity on disk".
// A trusted "project -> its model" registry is separate product work named in entry
// 117 of the unified transfer register.
namespace DPO;

using System.Globalization;
using System.Runtime.CompilerServices;

/// <summary>
/// Identifiers for live parameter objects: one object has one immutable identifier.
/// </summary>
internal static class DpoLiveParameterHandles
{
    // The "parameter object -> its identifier" table. The key is held WEAKLY: the entry disappears
    // with the object, so the table does not keep unloaded models in memory.
    private static readonly ConditionalWeakTable<object, string> Handles = new();

    // The lock for issuing a new identifier protects both the counter and the table insertion,
    // preventing two threads from issuing different identifiers to the same object.
    private static readonly object IssueGate = new();

    // A monotonically increasing counter of issued identifiers. It grows without repetition, so
    // two different objects cannot receive the same string.
    private static long _issuedCount;

    /// <summary>
    /// Return this parameter object's immutable identifier: one object has one string.
    /// </summary>
    internal static string Handle(object parameter)
    {
        // A null reference has no identifier: this is a caller error, not a weight state.
        ArgumentNullException.ThrowIfNull(parameter);

        // Lock-free fast path: simply read the identifier of an already known object.
        if (Handles.TryGetValue(parameter, out var known))
            return known;

        // Issue new identifiers under the lock so the counter and entry change together.
        lock (IssueGate)
        {
            // Recheck under the lock: an identifier may have been issued while this thread waited.
            if (Handles.TryGetValue(parameter, out var issuedMeanwhile))
                return issuedMeanwhile;

            // Take the next counter value and format it with the invariant culture so the string does not depend
            // on machine settings.
            var issued = "живой-" + (++_issuedCount).ToString(CultureInfo.InvariantCulture);

            // The entry remains bound to this object for the object's entire lifetime.
            Handles.Add(parameter, issued);

            // Return the issued identifier to the caller.
            return issued;
        }
    }
}
