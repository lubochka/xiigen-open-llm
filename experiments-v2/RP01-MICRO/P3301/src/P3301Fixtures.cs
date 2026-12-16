// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// The data of experiment P33-PRIMARY-01 and isolated implementations of contracts.
//
// There is NOT a single copied line of a product algorithm here: the route
// classifier itself is executed from project 29 by a reference to the project.
// This file holds only the set of rows assigned by the passport and two
// empty implementations of contracts without which the product object cannot be built.

using SemanticCompiler29;

namespace P3301Experiment;

// One row of the panel: the set of features, the text and the reference route.
// The features and the text are TWO inputs of one and the same row: the features go into
// the trained overload, the text into the ordinary one. There is one reference per row.
internal sealed record PanelRow(string Id, int[] Features, string Text, Domain Gold);

// One lesson: a set of features and the label of the route that it is taught.
internal sealed record TrainRow(int[] Features, Domain Label);

internal static class P3301Fixtures
{
    // The set R-NATIVE, the section "trained routing native Domain"
    // (the file docs/plans/replanning-possible-diffs/experimets/35-P-fixture-packs.md).
    // Six lessons: two for each of the three routes.
    public static IReadOnlyList<TrainRow> Train { get; } = new[]
    {
        new TrainRow([10, 11], Domain.CODE_Q),
        new TrainRow([10, 12], Domain.CODE_Q),
        new TrainRow([20, 21], Domain.PLAN),
        new TrainRow([20, 22], Domain.PLAN),
        new TrainRow([30, 31], Domain.BUG),
        new TrainRow([30, 32], Domain.BUG),
    };

    // The examination panel of the same set: six rows, the same features
    // plus a text for the ordinary overload. The reference is set by the set and not invented.
    public static IReadOnlyList<PanelRow> Panel { get; } = new[]
    {
        new PanelRow("E1", [10, 11], "explain method",      Domain.CODE_Q),
        new PanelRow("E2", [10, 12], "describe return",     Domain.CODE_Q),
        new PanelRow("E3", [20, 21], "plan implementation", Domain.PLAN),
        new PanelRow("E4", [20, 22], "build workflow",      Domain.PLAN),
        new PanelRow("E5", [30, 31], "fix null error",      Domain.BUG),
        new PanelRow("E6", [30, 32], "debug exception",     Domain.BUG),
    };

    // A cyclic shift of the labels for the control arm C: we train the same six
    // sets of features with other labels. If the trained memory is really
    // read, the answers must change.
    public static Domain Shift(Domain label) => label switch
    {
        Domain.CODE_Q => Domain.PLAN,
        Domain.PLAN   => Domain.BUG,
        Domain.BUG    => Domain.CODE_Q,
        _             => label,
    };

    // The lessons of arm C: the same features, shifted labels.
    public static IReadOnlyList<TrainRow> TrainShifted { get; } =
        Train.Select(row => new TrainRow(row.Features, Shift(row.Label))).ToArray();

    // The split of the text of a row of the panel into tokens is the input of the ordinary overload
    // `Classify(string[])`. There is no markup tailored to the reference here: the text
    // is simply cut by spaces.
    public static string[] Tokenize(string text)
        => text.Split(' ', StringSplitOptions.RemoveEmptyEntries);

    // The ceiling of a constant answer: how many rows of the panel an agent would close
    // that always answers with one and the same most frequent label.
    public static int ConstantAnswerCeiling()
        => Panel.GroupBy(row => row.Gold).Max(group => group.Count());
}

// An isolated storage: the product constructor requires the contract, but
// the route classifier does not touch it when computing the answer. We keep it in memory.
internal sealed class IsolatedCompilerStorage : ICompilerStorage
{
    private readonly Dictionary<string, PipelineOutput> _saved = new(StringComparer.Ordinal);

    public int SaveCallCount { get; private set; }
    public int LoadCallCount { get; private set; }

    public void Save(string key, PipelineOutput output)
    {
        SaveCallCount++;
        _saved[key] = output;
    }

    public PipelineOutput? Load(string key)
    {
        LoadCallCount++;
        return _saved.TryGetValue(key, out var value) ? value : null;
    }
}

// An isolated event journal: it counts the calls so that the report can
// honestly say whether the classifier called the journal during the experiment.
internal sealed class IsolatedCompilerEventLogger : ICompilerEventLogger
{
    private readonly List<StandardEvent> _events = [];

    public int LogCallCount => _events.Count;

    public void Log(StandardEvent evt) => _events.Add(evt);
}
