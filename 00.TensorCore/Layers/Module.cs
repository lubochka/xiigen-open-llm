// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using TensorCore.Core;

namespace TensorCore.Layers;

// Base class for all neural network layers.
// Analogous to torch.nn.Module. Stores parameters and child layers.
public abstract class Module
{
    private readonly Dictionary<string, Parameter> _parameters = new();
    private readonly Dictionary<string, Module>    _submodules = new();

    // Register a trainable parameter — called in the subclass constructor
    protected void RegisterParameter(string name, Parameter parameter)
        => _parameters[name] = parameter;

    // Register a child layer (submodule)
    protected void RegisterModule(string name, Module module)
        => _submodules[name] = module;

    // All parameters of this layer and all nested layers, recursively.
    // Used by the optimizer to update weights.
    public IEnumerable<Parameter> Parameters()
    {
        foreach (var p in _parameters.Values)
            yield return p;

        foreach (var sub in _submodules.Values)
        foreach (var p in sub.Parameters())
            yield return p;
    }

    // Returns parameters with a stable path built from registration names,
    // without exposing the internal mutable module dictionaries to the caller.
    protected IEnumerable<(string Name, Parameter Parameter)> NamedParameters()
        => NamedParameters(prefix: null);

    private IEnumerable<(string Name, Parameter Parameter)> NamedParameters(string? prefix)
    {
        foreach (var (name, parameter) in _parameters)
        {
            yield return (
                prefix is null ? name : $"{prefix}.{name}",
                parameter);
        }

        foreach (var (name, submodule) in _submodules)
        {
            var childPrefix = prefix is null ? name : $"{prefix}.{name}";
            foreach (var entry in submodule.NamedParameters(childPrefix))
                yield return entry;
        }
    }

    // FIX-LFT transfer, plan 55-frozen-linear-transpose-cache.md, from experiment
    // FTR01. Every layer in this tree, this one included, returned exactly once
    // even when the same object is registered under more than one name. A caller
    // that must reach every layer of a model — for example all of its linear
    // layers — walks this instead of reading the registration dictionaries or
    // using reflection.
    internal IEnumerable<Module> RegisteredModulesByIdentity()
    {
        // Identity, not value: two different layers holding equal numbers are two
        // layers. Module does not override equality, so this set compares objects.
        var seen = new HashSet<Module>();
        var pending = new Stack<Module>();
        pending.Push(this);

        while (pending.Count > 0)
        {
            var current = pending.Pop();

            // A module reached a second time is skipped, which also means a tree
            // that registers a shared layer twice cannot loop or repeat it.
            if (!seen.Add(current))
                continue;

            yield return current;

            foreach (var submodule in current._submodules.Values)
                pending.Push(submodule);
        }
    }

    // Clear the gradients of all parameters before a new iteration
    public void ZeroGrad()
    {
        foreach (var p in Parameters())
            p.ZeroGrad();
    }
}
