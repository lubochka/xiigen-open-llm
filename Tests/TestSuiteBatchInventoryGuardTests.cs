// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using System.Text;

namespace LlmFromScratch.Tests;

// These tests bite the batch ladder itself and do not launch the suite: what is checked is
// the inventory of classes, the first-match assignment and the frozen snapshot of the legacy state.
public sealed class TestSuiteBatchInventoryGuardTests
{
    private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);
    private static readonly Lazy<ActualRepositoryInventoryContext> ActualRepositoryInventory =
        new(BuildActualRepositoryInventory, isThreadSafe: true);

    [Fact]
    public void CanonicalManifestRejectsSchemaOrderDuplicateAndExactMethodMutations()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var batchesPath = Path.Combine(owner.RootPath, "batches.tsv");
            WriteText(
                batchesPath,
                string.Join(
                    '\n',
                    TestSuiteBatchManifest.BatchHeader,
                    "02\tdup\tDuplicate one\tTests/bin/Release/net9.0/Synthetic.Tests.dll\tFullyQualifiedName~Alpha\t1\ttrue\tany\tSynthetic first row.",
                    "03\tdup\tDuplicate two\tTests/bin/Release/net9.0/Synthetic.Tests.dll\tFullyQualifiedName~Beta\t1\ttrue\tany\tSynthetic duplicate row.",
                    "04\texact\tExact method\tTests/bin/Release/net9.0/Synthetic.Tests.dll\tFullyQualifiedName=Synthetic.AlphaTests.Works\t1\ttrue\tany\tFocused syntax must stay outside canonical.",
                    "05\tshort\tShort row\tOnlyFive\tColumns") + "\n");

            var result = TestSuiteBatchManifest.ReadBatchRows(
                batchesPath,
                requireCanonicalFilters: true);

            Assert.Contains(result.Problems, problem => problem.StartsWith("batch_manifest_order_gap_line:", StringComparison.Ordinal));
            Assert.Contains("batch_manifest_duplicate_batch_id:dup", result.Problems);
            Assert.Contains("canonical_exact_method_filter_rejected:exact", result.Problems);
            Assert.Contains(result.Problems, problem => problem.StartsWith("batch_manifest_schema_line:", StringComparison.Ordinal));
        });

    [Fact]
    public void ManifestAssemblyCoverageRejectsUnknownAndMissingDll()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var repoRoot = owner.RootPath;
            CreateTestProject(repoRoot, "TestsA", "SyntheticA.Tests", ClassSource("Synthetic.AlphaTests"));
            CreateTestProject(repoRoot, "TestsB", "SyntheticB.Tests", ClassSource("Synthetic.BetaTests"));
            var batchesPath = Path.Combine(repoRoot, "tools", "test-batches", "batches.tsv");
            WriteText(
                batchesPath,
                Manifest(
                    Row("01", "alpha", "TestsA/bin/Release/net9.0/SyntheticA.Tests.dll", "FullyQualifiedName~Alpha"),
                    Row("02", "ghost", "Ghost/bin/Release/net9.0/Ghost.Tests.dll", "*")));

            var report = TestSuiteBatchManifest.ValidateRepository(
                repoRoot,
                batchesPath,
                snapshotPath: null,
                options: TestSuiteBatchGuardOptions.Synthetic);

            Assert.Contains("batch_manifest_missing_test_assembly:TestsB/bin/Release/net9.0/SyntheticB.Tests.dll", report.Problems);
            Assert.Contains("batch_manifest_unknown_dll:Ghost/bin/Release/net9.0/Ghost.Tests.dll", report.Problems);
        });

    [Fact]
    public void EffectiveAssignmentGuardRejectsOmissionAndDuplicateEffectiveRows()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var repoRoot = owner.RootPath;
            CreateTestProject(
                repoRoot,
                "Tests",
                "Synthetic.Tests",
                string.Join('\n', ClassSource("Synthetic.AlphaTests"), ClassSource("Synthetic.BetaTests")));
            var batchesPath = Path.Combine(repoRoot, "tools", "test-batches", "batches.tsv");
            WriteText(
                batchesPath,
                Manifest(Row("01", "alpha-only", "Tests/bin/Release/net9.0/Synthetic.Tests.dll", "FullyQualifiedName~Alpha")));

            var omission = TestSuiteBatchManifest.ValidateRepository(
                repoRoot,
                batchesPath,
                snapshotPath: null,
                options: TestSuiteBatchGuardOptions.Synthetic);

            Assert.Contains(omission.Problems, problem => problem.Contains("Synthetic.BetaTests:count=0", StringComparison.Ordinal));
            Assert.Contains(omission.Problems, problem => problem.Contains("batch_manifest_unassigned_class:Tests/bin/Release/net9.0/Synthetic.Tests.dll|Synthetic.BetaTests", StringComparison.Ordinal));

            WriteText(
                batchesPath,
                Manifest(
                    Row("01", "wildcard-a", "Tests/bin/Release/net9.0/Synthetic.Tests.dll", "*"),
                    Row("02", "wildcard-b", "Tests/bin/Release/net9.0/Synthetic.Tests.dll", "*")));

            var duplicate = TestSuiteBatchManifest.ValidateRepository(
                repoRoot,
                batchesPath,
                snapshotPath: null,
                options: TestSuiteBatchGuardOptions.Synthetic);

            Assert.Contains(duplicate.Problems, problem => problem.Contains("Synthetic.AlphaTests:count=2", StringComparison.Ordinal));
            Assert.Contains(duplicate.Problems, problem => problem.Contains("Synthetic.BetaTests:count=2", StringComparison.Ordinal));
        });

    [Fact]
    public void AtomicGroupMovedToWrongBatchFails()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var repoRoot = owner.RootPath;
            CreateTestProject(
                repoRoot,
                "Tests",
                "Synthetic.Tests",
                ClassSource("Synthetic.DesignConversionLiveLocalServerTests"));
            var batchesPath = Path.Combine(repoRoot, "tools", "test-batches", "batches.tsv");
            WriteText(
                batchesPath,
                Manifest(
                    Row("01", "core-m-z-and-remainder", "Tests/bin/Release/net9.0/Synthetic.Tests.dll", "FullyQualifiedName~DesignConversionLiveLocalServer"),
                    Row("02", "design-conversion-local-host", "Tests/bin/Release/net9.0/Synthetic.Tests.dll", "*")));
            var options = TestSuiteBatchGuardOptions.Synthetic with
            {
                EnforceAtomicGroups = true,
                RequireAtomicGroupMembers = false
            };

            var report = TestSuiteBatchManifest.ValidateRepository(
                repoRoot,
                batchesPath,
                snapshotPath: null,
                options: options);

            Assert.Contains(report.Problems, problem => problem.StartsWith("atomic_group_wrong_batch:", StringComparison.Ordinal));
        });

    [Fact]
    public void SnapshotGuardRejectsMissingExtraWrongBatchWrongCountHashAndMovedPath()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var repoRoot = owner.RootPath;
            CreateTestProject(
                repoRoot,
                "Tests",
                "Synthetic.Tests",
                string.Join('\n', ClassSource("Synthetic.AlphaTests"), ClassSource("Synthetic.BetaTests")));
            var batchesPath = Path.Combine(repoRoot, "tools", "test-batches", "batches.tsv");
            var snapshotPath = Path.Combine(repoRoot, "Tests", "TestSuiteBatchLegacySnapshot.txt");
            WriteText(
                batchesPath,
                Manifest(Row("01", "synthetic-all", "Tests/bin/Release/net9.0/Synthetic.Tests.dll", "*")));
            var baseline = TestSuiteBatchManifest.ValidateRepository(
                repoRoot,
                batchesPath,
                snapshotPath: null,
                options: TestSuiteBatchGuardOptions.Synthetic);
            var rows = TestSuiteBatchManifest.CreateSnapshotRows(baseline.Assignments).ToArray();
            WriteText(snapshotPath, TestSuiteBatchManifest.CreateSnapshotText(rows));

            var clean = TestSuiteBatchManifest.ValidateRepository(
                repoRoot,
                batchesPath,
                snapshotPath,
                options: TestSuiteBatchGuardOptions.Synthetic with { RequireSnapshot = true });
            AssertNoProblems(clean);

            AssertSnapshotProblem(
                repoRoot,
                batchesPath,
                snapshotPath,
                TestSuiteBatchManifest.CreateSnapshotText(rows.Skip(1)),
                "legacy_snapshot_missing_current_row:");
            AssertSnapshotProblem(
                repoRoot,
                batchesPath,
                snapshotPath,
                TestSuiteBatchManifest.CreateSnapshotText(rows.Concat([new("Tests/bin/Release/net9.0/Synthetic.Tests.dll", "Synthetic.GammaTests", "Tests/GammaTests.cs", "synthetic-all")])),
                "legacy_snapshot_extra_stale_row:");
            AssertSnapshotProblem(
                repoRoot,
                batchesPath,
                snapshotPath,
                TestSuiteBatchManifest.CreateSnapshotText(rows.Select(row =>
                    row.ClassFqn == "Synthetic.AlphaTests"
                        ? row with { BatchId = "wrong-batch" }
                        : row)),
                "legacy_snapshot_missing_current_row:");
            AssertSnapshotProblem(
                repoRoot,
                batchesPath,
                snapshotPath,
                TestSuiteBatchManifest.CreateSnapshotText(rows).Replace("total_classes\t2", "total_classes\t99", StringComparison.Ordinal),
                "legacy_snapshot_total_mismatch:");
            AssertSnapshotProblem(
                repoRoot,
                batchesPath,
                snapshotPath,
                TestSuiteBatchManifest.CreateSnapshotText(rows).Replace("body_sha256\t", "body_sha256\t0000", StringComparison.Ordinal),
                "legacy_snapshot_hash_mismatch:");
            AssertSnapshotProblem(
                repoRoot,
                batchesPath,
                snapshotPath,
                TestSuiteBatchManifest.CreateSnapshotText(rows.Select(row =>
                    row.ClassFqn == "Synthetic.BetaTests"
                        ? row with { SourcePath = "Tests/MovedBetaTests.cs" }
                        : row)),
                "legacy_snapshot_extra_stale_row:");
        });

    [Fact]
    public void SnapshotHashUsesCanonicalLfForLfAndCrlfFiles()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var repoRoot = owner.RootPath;
            CreateTestProject(
                repoRoot,
                "Tests",
                "Synthetic.Tests",
                string.Join('\n', ClassSource("Synthetic.AlphaTests"), ClassSource("Synthetic.BetaTests")));
            var batchesPath = Path.Combine(repoRoot, "tools", "test-batches", "batches.tsv");
            var snapshotPath = Path.Combine(repoRoot, "Tests", "TestSuiteBatchLegacySnapshot.txt");
            WriteText(
                batchesPath,
                Manifest(Row("01", "synthetic-all", "Tests/bin/Release/net9.0/Synthetic.Tests.dll", "*")));

            var baseline = TestSuiteBatchManifest.ValidateRepository(
                repoRoot,
                batchesPath,
                snapshotPath: null,
                options: TestSuiteBatchGuardOptions.Synthetic);
            var rows = TestSuiteBatchManifest.CreateSnapshotRows(baseline.Assignments).ToArray();
            var lfSnapshot = TestSuiteBatchManifest.CreateSnapshotText(rows);
            var crlfSnapshot = lfSnapshot.Replace("\n", "\r\n", StringComparison.Ordinal);

            Assert.False(lfSnapshot.Contains("\r\n", StringComparison.Ordinal), "Snapshot writer must emit LF-only text.");
            Assert.Equal(
                SnapshotHeaderValue(lfSnapshot, "body_sha256"),
                SnapshotHeaderValue(crlfSnapshot, "body_sha256"));

            WriteText(snapshotPath, lfSnapshot);
            AssertNoProblems(TestSuiteBatchManifest.ValidateRepository(
                repoRoot,
                batchesPath,
                snapshotPath,
                options: TestSuiteBatchGuardOptions.Synthetic with { RequireSnapshot = true }));

            WriteText(snapshotPath, crlfSnapshot);
            AssertNoProblems(TestSuiteBatchManifest.ValidateRepository(
                repoRoot,
                batchesPath,
                snapshotPath,
                options: TestSuiteBatchGuardOptions.Synthetic with { RequireSnapshot = true }));
        });

    [Fact]
    public void WeakSnapshotAcceptsCurrentWeakRowsAlreadyAllowedByBaseline()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var fixture = CreateWeakSnapshotFixture(
                owner.RootPath,
                string.Join('\n', ClassSource("Synthetic.AlphaTests"), ClassSource("Synthetic.LegacyLooseTests")),
                Row("01", "alpha", "Tests/bin/Release/net9.0/Synthetic.Tests.dll", "FullyQualifiedName~Alpha"),
                Row("02", "remainder", "Tests/bin/Release/net9.0/Synthetic.Tests.dll", "*"));
            var weakRows = TestSuiteBatchManifest.CreateWeakSnapshotRows(fixture.Report.Assignments).ToArray();
            WriteText(fixture.ActiveSnapshotPath, TestSuiteBatchManifest.CreateSnapshotText(weakRows));
            WriteText(fixture.WeakBaselinePath, TestSuiteBatchManifest.CreateSnapshotText(weakRows));

            var report = ValidateWeakFixture(fixture);

            AssertNoProblems(report);
            Assert.Contains(weakRows, row => row.ClassFqn == "Synthetic.LegacyLooseTests");
            Assert.DoesNotContain(weakRows, row => row.ClassFqn == "Synthetic.AlphaTests");
        });

    [Fact]
    public void WeakSnapshotRejectsStrongClassLeftInActiveSnapshot()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var fixture = CreateWeakSnapshotFixture(
                owner.RootPath,
                string.Join('\n', ClassSource("Synthetic.AlphaTests"), ClassSource("Synthetic.LegacyLooseTests")),
                Row("01", "alpha", "Tests/bin/Release/net9.0/Synthetic.Tests.dll", "FullyQualifiedName~Alpha"),
                Row("02", "remainder", "Tests/bin/Release/net9.0/Synthetic.Tests.dll", "*"));
            var weakRows = TestSuiteBatchManifest.CreateWeakSnapshotRows(fixture.Report.Assignments).ToArray();
            var strongRow = TestSuiteBatchManifest.CreateSnapshotRows(fixture.Report.Assignments)
                .Single(row => row.ClassFqn == "Synthetic.AlphaTests");
            WriteText(fixture.ActiveSnapshotPath, TestSuiteBatchManifest.CreateSnapshotText(weakRows.Append(strongRow)));
            WriteText(fixture.WeakBaselinePath, TestSuiteBatchManifest.CreateSnapshotText(weakRows.Append(strongRow)));

            var report = ValidateWeakFixture(fixture);

            Assert.Contains(report.Problems, problem =>
                problem.StartsWith("legacy_weak_snapshot_active_row_has_strong_batch_signal_remove_from_snapshot:", StringComparison.Ordinal));
        });

    [Fact]
    public void WeakSnapshotRejectsMissingCurrentWeakRowFromActiveSnapshot()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var fixture = CreateWeakSnapshotFixture(
                owner.RootPath,
                ClassSource("Synthetic.LegacyLooseTests"),
                Row("01", "remainder", "Tests/bin/Release/net9.0/Synthetic.Tests.dll", "*"));
            var weakRows = TestSuiteBatchManifest.CreateWeakSnapshotRows(fixture.Report.Assignments).ToArray();
            WriteText(fixture.ActiveSnapshotPath, TestSuiteBatchManifest.CreateSnapshotText(Array.Empty<TestSuiteBatchSnapshotRow>()));
            WriteText(fixture.WeakBaselinePath, TestSuiteBatchManifest.CreateSnapshotText(weakRows));

            var report = ValidateWeakFixture(fixture);

            Assert.Contains(report.Problems, problem =>
                problem.StartsWith("legacy_weak_snapshot_missing_current_weak_row:", StringComparison.Ordinal));
        });

    [Fact]
    public void WeakSnapshotRejectsNewWeakClassOutsideBaselineWithHumanRoutingHint()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var fixture = CreateWeakSnapshotFixture(
                owner.RootPath,
                ClassSource("Synthetic.LegacyLooseTests"),
                Row("01", "remainder", "Tests/bin/Release/net9.0/Synthetic.Tests.dll", "*"));
            var weakRows = TestSuiteBatchManifest.CreateWeakSnapshotRows(fixture.Report.Assignments).ToArray();
            WriteText(fixture.ActiveSnapshotPath, TestSuiteBatchManifest.CreateSnapshotText(weakRows));
            WriteText(fixture.WeakBaselinePath, TestSuiteBatchManifest.CreateSnapshotText(weakRows));
            WriteText(Path.Combine(owner.RootPath, "Tests", "Synthetic_NewLooseTests.cs"), ClassSource("Synthetic.NewLooseTests"));

            var report = ValidateWeakFixture(fixture);

            Assert.Contains(report.Problems, problem =>
                problem.StartsWith("new_test_class_without_strong_batch_signal:", StringComparison.Ordinal) &&
                problem.Contains("Не добавляйте его в active snapshot", StringComparison.Ordinal) &&
                problem.Contains("FullyQualifiedName~", StringComparison.Ordinal) &&
                problem.Contains("tools/test-batches/batches.tsv", StringComparison.Ordinal));
        });

    [Fact]
    public void WeakBaselineExternalAnchorRejectsGrowingBaselineEvenWhenHeadersAreInternallyValid()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var fixture = CreateWeakSnapshotFixture(
                owner.RootPath,
                string.Join('\n', ClassSource("Synthetic.LegacyLooseTests"), ClassSource("Synthetic.NewLooseTests")),
                Row("01", "remainder", "Tests/bin/Release/net9.0/Synthetic.Tests.dll", "*"));
            var allWeakRows = TestSuiteBatchManifest.CreateWeakSnapshotRows(fixture.Report.Assignments).ToArray();
            var oldWeakRows = allWeakRows
                .Where(row => row.ClassFqn == "Synthetic.LegacyLooseTests")
                .ToArray();
            var immutableAnchor = SnapshotHeaderValue(
                TestSuiteBatchManifest.CreateSnapshotText(oldWeakRows),
                "body_sha256");

            // This scenario imitates a dangerous edit: a new weak class
            // was added both to the active snapshot and to the baseline, with the local
            // header hashes recomputed. Without an external anchor the guard would accept such a growth.
            WriteText(fixture.ActiveSnapshotPath, TestSuiteBatchManifest.CreateSnapshotText(allWeakRows));
            WriteText(fixture.WeakBaselinePath, TestSuiteBatchManifest.CreateSnapshotText(allWeakRows));

            var report = ValidateWeakFixture(fixture, immutableAnchor);

            var problem = Assert.Single(report.Problems);
            Assert.StartsWith("legacy_weak_baseline_anchor_mismatch:", problem, StringComparison.Ordinal);
            Assert.Contains("baseline_is_immutable", problem, StringComparison.Ordinal);
        });

    [Fact]
    public void WeakSnapshotBareClassHintNamesDeclaredPrefixesInsteadOfSnapshotAppend()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var fixture = CreateWeakSnapshotFixture(
                owner.RootPath,
                ClassSource("Synthetic.AlphaTests"),
                Row("01", "alpha", "Tests/bin/Release/net9.0/Synthetic.Tests.dll", "FullyQualifiedName~Alpha"),
                Row("02", "remainder", "Tests/bin/Release/net9.0/Synthetic.Tests.dll", "*"));
            WriteText(fixture.ActiveSnapshotPath, TestSuiteBatchManifest.CreateSnapshotText(Array.Empty<TestSuiteBatchSnapshotRow>()));
            WriteText(fixture.WeakBaselinePath, TestSuiteBatchManifest.CreateSnapshotText(Array.Empty<TestSuiteBatchSnapshotRow>()));
            WriteText(Path.Combine(owner.RootPath, "Tests", "BareWeakTests.cs"), ClassSource("BareWeakTests"));

            var report = ValidateWeakFixture(fixture);

            Assert.Contains(report.Problems, problem =>
                problem.Contains("BareWeakTests", StringComparison.Ordinal) &&
                problem.Contains("Класс попал только в wildcard-остаток", StringComparison.Ordinal) &&
                problem.Contains("alpha:FullyQualifiedName~Alpha", StringComparison.Ordinal));
        });

    [Fact]
    public void WeakSnapshotExplicitPrefixMakesNewClassStrongWithoutTouchingSnapshot()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var fixture = CreateWeakSnapshotFixture(
                owner.RootPath,
                string.Join('\n', ClassSource("Synthetic.LegacyLooseTests"), ClassSource("Synthetic.GammaTests")),
                Row("01", "gamma", "Tests/bin/Release/net9.0/Synthetic.Tests.dll", "FullyQualifiedName~Gamma"),
                Row("02", "remainder", "Tests/bin/Release/net9.0/Synthetic.Tests.dll", "*"));
            var weakRows = TestSuiteBatchManifest.CreateWeakSnapshotRows(fixture.Report.Assignments).ToArray();
            WriteText(fixture.ActiveSnapshotPath, TestSuiteBatchManifest.CreateSnapshotText(weakRows));
            WriteText(fixture.WeakBaselinePath, TestSuiteBatchManifest.CreateSnapshotText(weakRows));

            var report = ValidateWeakFixture(fixture);

            AssertNoProblems(report);
            Assert.DoesNotContain(weakRows, row => row.ClassFqn == "Synthetic.GammaTests");
        });

    [Fact]
    public void WeakSnapshotCanShrinkAfterExistingWeakClassGetsStrongSignal()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var fixture = CreateWeakSnapshotFixture(
                owner.RootPath,
                ClassSource("Synthetic.LegacyLooseTests"),
                Row("01", "remainder", "Tests/bin/Release/net9.0/Synthetic.Tests.dll", "*"));
            var legacyWeakRows = TestSuiteBatchManifest.CreateWeakSnapshotRows(fixture.Report.Assignments).ToArray();
            WriteText(fixture.ActiveSnapshotPath, TestSuiteBatchManifest.CreateSnapshotText(legacyWeakRows));
            WriteText(fixture.WeakBaselinePath, TestSuiteBatchManifest.CreateSnapshotText(legacyWeakRows));
            WriteText(
                fixture.BatchesPath,
                Manifest(
                    Row("01", "remainder", "Tests/bin/Release/net9.0/Synthetic.Tests.dll", "FullyQualifiedName~LegacyLoose"),
                    Row("02", "later-remainder", "Tests/bin/Release/net9.0/Synthetic.Tests.dll", "*")));

            var staleActive = ValidateWeakFixture(fixture);
            Assert.Contains(staleActive.Problems, problem =>
                problem.StartsWith("legacy_weak_snapshot_active_row_has_strong_batch_signal_remove_from_snapshot:", StringComparison.Ordinal));

            WriteText(fixture.ActiveSnapshotPath, TestSuiteBatchManifest.CreateSnapshotText(Array.Empty<TestSuiteBatchSnapshotRow>()));
            AssertNoProblems(ValidateWeakFixture(fixture));
        });

    [Fact]
    public void LinkedCompileSourceHasSeparateAssemblyIdentity()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var repoRoot = owner.RootPath;
            WriteText(Path.Combine(repoRoot, "SharedLinkedTests.cs"), ClassSource("Synthetic.SharedLinkedTests"));
            CreateTestProject(repoRoot, "TestsA", "SyntheticA.Tests", source: null, linkedSources: ["..\\SharedLinkedTests.cs"]);
            CreateTestProject(repoRoot, "TestsB", "SyntheticB.Tests", source: null, linkedSources: ["../SharedLinkedTests.cs"]);
            var batchesPath = Path.Combine(repoRoot, "tools", "test-batches", "batches.tsv");
            WriteText(
                batchesPath,
                Manifest(
                    Row("01", "assembly-a", "TestsA/bin/Release/net9.0/SyntheticA.Tests.dll", "*"),
                    Row("02", "assembly-b", "TestsB/bin/Release/net9.0/SyntheticB.Tests.dll", "*")));

            var report = TestSuiteBatchManifest.ValidateRepository(
                repoRoot,
                batchesPath,
                snapshotPath: null,
                options: TestSuiteBatchGuardOptions.Synthetic);

            AssertNoProblems(report);
            Assert.Equal(
                ["TestsA/bin/Release/net9.0/SyntheticA.Tests.dll", "TestsB/bin/Release/net9.0/SyntheticB.Tests.dll"],
                report.Classes.Select(testClass => testClass.Dll).Order(StringComparer.Ordinal).ToArray());
            Assert.All(report.Classes, testClass => Assert.Equal("Synthetic.SharedLinkedTests", testClass.FullyQualifiedName));
        });

    [Fact]
    public void ActualRepositoryInventoryMatchesCheckedInSnapshot()
    {
        var repoRoot = TestSuiteBatchManifest.FindRepositoryRoot();
        var report = TestSuiteBatchManifest.ValidateRepository(repoRoot);

        // A Windows-only assembly is not executed in Linux/WSL but stays a part
        // of the inventory: the guard must notice its disappearance from the canonical ladder.
        AssertNoProblems(report);
        Assert.Equal(TestSuiteBatchManifest.CanonicalBatchCount, report.Rows.Count);
        Assert.Equal(3, report.Projects.Count);
        Assert.Equal(report.Classes.Count, report.Assignments.Count);
        Assert.Contains(report.Classes, testClass =>
            testClass.Dll == "Tests.ApiDashboardWpf/bin/Release/net9.0-windows/Tests.ApiDashboardWpf.dll" &&
            testClass.FullyQualifiedName == "ApiDashboardWindowInteractiveTests");
    }

    [Fact]
    public void ActualRepositoryLogicalLadderMetadataMapsSixteenPlannedBatchesToPhysicalRows()
    {
        var actualRepository = ActualRepositoryInventory.Value;
        var repoRoot = actualRepository.RepoRoot;
        var batchesPath = Path.Combine(repoRoot, "tools", "test-batches", "batches.tsv");
        var report = TestSuiteBatchManifest.ValidateRepository(repoRoot, actualRepository.Inventory);
        var metadata = TestSuiteBatchManifest.ReadLogicalLadderMetadata(batchesPath);

        AssertNoProblems(report);
        Assert.Empty(metadata.Problems);
        Assert.Equal(TestSuiteBatchManifest.LogicalLadderVersion, metadata.Version);
        Assert.Equal(TestSuiteBatchManifest.CanonicalBatchCount, metadata.DeclaredPhysicalRowCount);
        Assert.Equal(TestSuiteBatchManifest.PlannedLogicalBatchCount, metadata.LogicalBatches.Count);
        Assert.Equal(TestSuiteBatchManifest.LogicalRuleCount, metadata.Rules.Count);

        var mappedPhysicalRows = metadata.LogicalBatches
            .SelectMany(batch => batch.PhysicalBatchIds)
            .Order(StringComparer.Ordinal)
            .ToArray();
        var canonicalPhysicalRows = report.Rows
            .Select(row => row.BatchId)
            .Order(StringComparer.Ordinal)
            .ToArray();
        Assert.Equal(canonicalPhysicalRows, mappedPhysicalRows);

        // The ladder of test groups as a live file and a classification rule
        // (internal number 249) forbids hiding the desktop Windows assembly
        // for the sake of a green number: the logical row must explicitly show
        // the physical WPF group and the reason of the Windows-only status.
        var windowsDesktop = Assert.Single(
            metadata.LogicalBatches,
            batch => batch.PhysicalBatchIds.Contains("api-dashboard-wpf-windows", StringComparer.Ordinal));
        Assert.Equal("16", windowsDesktop.Order);
        Assert.Contains("windows", windowsDesktop.HumanStatus, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void LogicalLadderMetadataRejectsUnknownDuplicateAndUnmappedPhysicalRows()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var actualRepository = ActualRepositoryInventory.Value;
            var repoRoot = actualRepository.RepoRoot;
            var canonicalBatchesPath = Path.Combine(repoRoot, "tools", "test-batches", "batches.tsv");
            var text = File.ReadAllText(canonicalBatchesPath, Utf8NoBom);

            AssertLogicalLadderMetadataProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                text.Replace(
                    "core-m-z-and-remainder\tplanned_batch=14",
                    "ghost-core-remainder\tplanned_batch=14",
                    StringComparison.Ordinal),
                "logical_ladder_unknown_physical_batch:ghost-core-remainder");

            AssertLogicalLadderMetadataProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                text.Replace(
                    "core-a-f,core-g-l,logical-topology-and-result-gap\tplanned_batch=13",
                    "core-a-f,core-g-l,logical-topology-and-result-gap,core-m-z-and-remainder\tplanned_batch=13",
                    StringComparison.Ordinal),
                "logical_ladder_duplicate_physical_batch:core-m-z-and-remainder");

            AssertLogicalLadderMetadataProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                text.Replace(
                    ",core-m-z-and-remainder\tplanned_batch=14",
                    "\tplanned_batch=14",
                    StringComparison.Ordinal),
                "logical_ladder_unmapped_physical_batch:core-m-z-and-remainder");
        });

    [Fact]
    public void ActualRepositoryRepresentativeClassesFollowSevenStepLadder()
    {
        var actualRepository = ActualRepositoryInventory.Value;
        var report = TestSuiteBatchManifest.ValidateRepository(actualRepository.RepoRoot, actualRepository.Inventory);

        AssertNoProblems(report);

        var expectedAssignments = new[]
        {
            ("Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll", "DesignConversionLiveLocalServerTests", "design-conversion-live-local-server-method-diagnostic"),
            ("Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll", "ServerOwnedContinuousLearningRegistryRootCapabilityTests", "platform-capability-oracles"),
            ("Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll", "DesignConversionDpoStorageTests", "design-conversion-dpo-storage"),
            ("Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll", "DesignConversionModelServerApiTests", "design-conversion-model-server-free"),
            ("Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll", "DesignConversionArtifactAccessPolicyTests", "design-conversion-remainder-a-m"),
            ("Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll", "Tests.DynamicGraphAccuracyMeterTests", "dynamic-graph"),
            ("Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll", "LlmFromScratch.Tests.TranslationDomainTests", "teaching-translation-dpo"),
            ("Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll", "PromptToTaskContractsTests", "orchestration-skills-wiki"),
            ("Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll", "LlmFromScratch.Tests.AdamWTests", "core-a-f"),
        };

        // These examples bind the steps of the ladder to classes that were really found.
        // The proof here is the identity of the class and not the number of theory rows:
        // one method with several data sets still has one
        // owner of the group.
        foreach (var (dll, classFqn, expectedBatchId) in expectedAssignments)
            AssertBatchAssignment(report, dll, classFqn, expectedBatchId);
    }

    [Fact]
    public void ActualRepositoryDesignConversionLiveLocalServerMethodDiagnosticBatchHasExactOneClassAndMethodMode()
    {
        var actualRepository = ActualRepositoryInventory.Value;
        var repoRoot = actualRepository.RepoRoot;
        var report = TestSuiteBatchManifest.ValidateRepository(repoRoot, actualRepository.Inventory);
        var expectedClasses = DesignConversionLiveLocalServerMethodDiagnosticClassFqns();
        var actualClasses = report.Assignments
            .Where(assignment => assignment.BatchId == "design-conversion-live-local-server-method-diagnostic")
            .Select(assignment => assignment.TestClass.FullyQualifiedName)
            .Order(StringComparer.Ordinal)
            .ToArray();
        var manifestRow = Assert.Single(
            report.Rows,
            row => row.BatchId == "design-conversion-live-local-server-method-diagnostic");
        var localHostRow = Assert.Single(report.Rows, row => row.BatchId == "design-conversion-local-host");
        var declaredTerms = manifestRow.Filter
            .Split('|')
            .Select(term => term["FullyQualifiedName~".Length..].TrimEnd('.'))
            .Order(StringComparer.Ordinal)
            .ToArray();

        AssertNoProblems(report);
        Assert.Equal("01", manifestRow.Order);
        Assert.Equal(expectedClasses, actualClasses);
        Assert.Equal(expectedClasses, declaredTerms);
        Assert.Equal(60, manifestRow.MinRows);
        // The dot in the filter separates a class from Extended/lookalike, while the old
        // row still keeps the family term for other local server classes.
        Assert.All(manifestRow.Filter.Split('|'), term => Assert.EndsWith(".", term, StringComparison.Ordinal));
        Assert.Contains("FullyQualifiedName~DesignConversionLiveLocalServer", localHostRow.Filter, StringComparison.Ordinal);
        Assert.DoesNotContain("FullyQualifiedName~DesignConversionLiveLocalServerTests.", localHostRow.Filter, StringComparison.Ordinal);
        Assert.DoesNotContain(report.Assignments, assignment =>
            assignment.BatchId == "design-conversion-local-host" &&
            assignment.TestClass.FullyQualifiedName == "DesignConversionLiveLocalServerTests");

        var overrideRows = TestSuiteBatchManifest.ReadLeafModeOverrides(
            Path.Combine(repoRoot, "tools", "test-batches", "leaf-mode-overrides.tsv"),
            report.Rows);
        var overrideRow = Assert.Single(
            overrideRows.Rows,
            row => row.BatchId == "design-conversion-live-local-server-method-diagnostic");
        Assert.Equal("method-diagnostic", overrideRow.LeafMode);
    }

    [Fact]
    public void ActualRepositoryDesignConversionLiveLocalServerMethodDiagnosticBatchRejectsRenameMissingExtraAssemblyRemainderAndWrongOverride()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var actualRepository = ActualRepositoryInventory.Value;
            var repoRoot = actualRepository.RepoRoot;
            var canonicalBatchesPath = Path.Combine(repoRoot, "tools", "test-batches", "batches.tsv");
            var canonicalOverridePath = Path.Combine(repoRoot, "tools", "test-batches", "leaf-mode-overrides.tsv");
            var text = File.ReadAllText(canonicalBatchesPath, Utf8NoBom);
            var overrideText = File.ReadAllText(canonicalOverridePath, Utf8NoBom);
            const string batchId = "design-conversion-live-local-server-method-diagnostic";
            const string renamedBatchId = "renamed-design-conversion-live-local-server-method-diagnostic";
            const string liveServerTerm = "FullyQualifiedName~DesignConversionLiveLocalServerTests.";
            const string extraTerm = "|FullyQualifiedName~DesignConversionLiveLocalServerTestsExtended.";
            const string canonicalDll = "Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll";
            const string wrongDll = "Tests/DesignConversion.ModelActivation.Tests/bin/Release/net9.0/DesignConversion.ModelActivation.Tests.dll";

            AssertDesignConversionLiveLocalServerMethodDiagnosticBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                text.Replace(batchId, renamedBatchId, StringComparison.Ordinal),
                "design_conversion_live_local_server_method_diagnostic_wrong_batch:");
            AssertDesignConversionLiveLocalServerMethodDiagnosticBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                text.Replace(liveServerTerm, "FullyQualifiedName~DesignConversionLiveLocalServerTestsMoved.", StringComparison.Ordinal),
                "design_conversion_live_local_server_method_diagnostic_filter_missing_exact_class:");
            AssertDesignConversionLiveLocalServerMethodDiagnosticBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                text.Replace(liveServerTerm + "\t60\ttrue", liveServerTerm + extraTerm + "\t60\ttrue", StringComparison.Ordinal),
                "design_conversion_live_local_server_method_diagnostic_filter_unexpected_term:");
            AssertDesignConversionLiveLocalServerMethodDiagnosticBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                text.Replace(
                    batchId + "\tЛокальный сервер конверсии дизайна: методы по одному\t" + canonicalDll,
                    batchId + "\tЛокальный сервер конверсии дизайна: методы по одному\t" + wrongDll,
                    StringComparison.Ordinal),
                "design_conversion_live_local_server_method_diagnostic_wrong_dll:");

            var withoutNamedBatch = string.Join(
                '\n',
                text.Split('\n').Where(line => !line.Contains(batchId, StringComparison.Ordinal)));
            AssertDesignConversionLiveLocalServerMethodDiagnosticBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                withoutNamedBatch + "\n",
                "design_conversion_live_local_server_method_diagnostic_wrong_batch:");

            AssertDesignConversionLiveLocalServerMethodDiagnosticOverrideProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                text,
                overrideText.Replace(
                    batchId + "\tmethod-diagnostic",
                    batchId + "\tpack",
                    StringComparison.Ordinal),
                "design_conversion_live_local_server_method_diagnostic_leaf_mode_override_wrong_mode:");
        });

    // It checks the live setting: the DPO store class is divided by methods only in its own group.
    [Fact]
    public void ActualRepositoryDesignConversionDpoStorageBatchUsesClassMethodPackOverride()
    {
        var actualRepository = ActualRepositoryInventory.Value;
        var repoRoot = actualRepository.RepoRoot;
        var report = TestSuiteBatchManifest.ValidateRepository(repoRoot, actualRepository.Inventory);
        var manifestRow = Assert.Single(
            report.Rows,
            row => row.BatchId == "design-conversion-dpo-storage");

        AssertNoProblems(report);
        Assert.Equal("08", manifestRow.Order);
        Assert.Contains("FullyQualifiedName~DesignConversionDpoStorage", manifestRow.Filter, StringComparison.Ordinal);
        Assert.Contains(report.Assignments, assignment =>
            assignment.BatchId == "design-conversion-dpo-storage" &&
            assignment.TestClass.FullyQualifiedName == "DesignConversionDpoStorageTests");

        var overrideRows = TestSuiteBatchManifest.ReadLeafModeOverrides(
            Path.Combine(repoRoot, "tools", "test-batches", "leaf-mode-overrides.tsv"),
            report.Rows);
        var overrideRow = Assert.Single(
            overrideRows.Rows,
            row => row.BatchId == "design-conversion-dpo-storage");
        Assert.Equal("class-method-pack", overrideRow.LeafMode);
    }

    // It checks the protection against breakages: a missed, wrong or foreign setting is rejected at once.
    [Fact]
    public void ActualRepositoryDesignConversionDpoStorageBatchRejectsMissingWrongAndForeignClassMethodPackOverride()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var actualRepository = ActualRepositoryInventory.Value;
            var repoRoot = actualRepository.RepoRoot;
            var canonicalBatchesPath = Path.Combine(repoRoot, "tools", "test-batches", "batches.tsv");
            var canonicalOverridePath = Path.Combine(repoRoot, "tools", "test-batches", "leaf-mode-overrides.tsv");
            var batchesText = File.ReadAllText(canonicalBatchesPath, Utf8NoBom);
            var overrideText = File.ReadAllText(canonicalOverridePath, Utf8NoBom);
            const string storageOverride = "design-conversion-dpo-storage\tclass-method-pack";

            AssertDesignConversionDpoStorageOverrideProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                batchesText,
                overrideText.Replace(
                    storageOverride,
                    "design-conversion-dpo-storage\tpack",
                    StringComparison.Ordinal),
                "design_conversion_dpo_storage_leaf_mode_override_wrong_mode:");

            var withoutStorageOverride = string.Join(
                '\n',
                overrideText.Split('\n').Where(line => !line.Contains(storageOverride, StringComparison.Ordinal)));
            AssertDesignConversionDpoStorageOverrideProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                batchesText,
                withoutStorageOverride + "\n",
                "design_conversion_dpo_storage_leaf_mode_override_row_count:");

            AssertDesignConversionDpoStorageOverrideProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                batchesText,
                overrideText.Replace(
                    "test-infrastructure-evidence-measurement\tmethod-diagnostic",
                    "test-infrastructure-evidence-measurement\tclass-method-pack",
                    StringComparison.Ordinal),
                "leaf_mode_override_class_method_pack_wrong_batch:test-infrastructure-evidence-measurement");
        });

    [Fact]
    public void DesignConversionLiveLocalServerMethodDiagnosticClassBoundaryRejectsSyntheticLookalikesWithoutAssigningThemToBatch()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var repoRoot = owner.RootPath;
            CreateTestProject(
                repoRoot,
                "Tests",
                "LlmFromScratch.Tests",
                source: null);
            WriteText(
                Path.Combine(repoRoot, "Tests", "DesignConversionLiveLocalServerTests.cs"),
                ClassSource("DesignConversionLiveLocalServerTests"));
            WriteText(
                Path.Combine(repoRoot, "Tests", "DesignConversionLiveLocalServerTestsExtended.cs"),
                ClassSource("DesignConversionLiveLocalServerTestsExtended"));
            WriteText(
                Path.Combine(repoRoot, "Tests", "Synthetic_DesignConversionLiveLocalServerTests.cs"),
                ClassSource("Synthetic.DesignConversionLiveLocalServerTests"));
            var batchesPath = Path.Combine(repoRoot, "tools", "test-batches", "batches.tsv");
            WriteText(
                batchesPath,
                Manifest(
                    Row(
                        "01",
                        "design-conversion-live-local-server-method-diagnostic",
                        "Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll",
                        DesignConversionLiveLocalServerMethodDiagnosticClassBoundaryFilter()),
                    Row(
                        "02",
                        "design-conversion-local-host",
                        "Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll",
                        "FullyQualifiedName~DesignConversionLiveLocalServer"),
                    Row("03", "remainder", "Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll", "*")));
            var options = TestSuiteBatchGuardOptions.Synthetic with
            {
                EnforceAtomicGroups = true,
                RequireAtomicGroupMembers = false
            };

            var report = TestSuiteBatchManifest.ValidateRepository(
                repoRoot,
                batchesPath,
                snapshotPath: null,
                options: options);
            var methodDiagnosticClasses = report.Assignments
                .Where(assignment => assignment.BatchId == "design-conversion-live-local-server-method-diagnostic")
                .Select(assignment => assignment.TestClass.FullyQualifiedName)
                .Order(StringComparer.Ordinal)
                .ToArray();
            var localHostClasses = report.Assignments
                .Where(assignment => assignment.BatchId == "design-conversion-local-host")
                .Select(assignment => assignment.TestClass.FullyQualifiedName)
                .Order(StringComparer.Ordinal)
                .ToArray();

            AssertNoProblems(report);
            Assert.Equal(DesignConversionLiveLocalServerMethodDiagnosticClassFqns(), methodDiagnosticClasses);
            Assert.Equal(
                ["DesignConversionLiveLocalServerTestsExtended", "Synthetic.DesignConversionLiveLocalServerTests"],
                localHostClasses);
        });

    [Fact]
    public void ActualRepositorySemanticCompilerSearchVectorBatchRejectsRenamedHumanGroup()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var repoRoot = TestSuiteBatchManifest.FindRepositoryRoot();
            var canonicalBatchesPath = Path.Combine(repoRoot, "tools", "test-batches", "batches.tsv");
            var renamedBatchesPath = Path.Combine(owner.RootPath, "renamed-semantic-search-batches.tsv");
            var text = File.ReadAllText(canonicalBatchesPath, Utf8NoBom);
            const string oldBatchId = "semantic-compiler-search-vector";
            const string renamedBatchId = "renamed-semantic-search-vector";

            Assert.Contains(oldBatchId, text, StringComparison.Ordinal);

            // The mutation changes only the name of the group. The filters stay the former ones, and
            // the guard must understand that the semantic group has lost its address.
            WriteText(
                renamedBatchesPath,
                text.Replace(oldBatchId, renamedBatchId, StringComparison.Ordinal));

            var report = TestSuiteBatchManifest.ValidateRepository(
                repoRoot,
                renamedBatchesPath);
            var semanticProblems = report.Problems
                .Where(problem => problem.StartsWith("semantic_compiler_search_vector_wrong_batch:", StringComparison.Ordinal))
                .ToArray();

            Assert.Equal(10, semanticProblems.Length);
            Assert.All(semanticProblems, problem =>
            {
                Assert.Contains("expected=semantic-compiler-search-vector", problem, StringComparison.Ordinal);
                Assert.Contains("actual=renamed-semantic-search-vector", problem, StringComparison.Ordinal);
                Assert.Contains("semantic compiler, search and vector-search classes must stay in their named human batch", problem, StringComparison.Ordinal);
            });
        });

    [Fact]
    public void ActualRepositoryOrchestrationRoutingProductBoundariesBatchHasExactSevenClasses()
    {
        var repoRoot = TestSuiteBatchManifest.FindRepositoryRoot();
        var report = TestSuiteBatchManifest.ValidateRepository(repoRoot);
        var expectedClasses = OrchestrationRoutingProductBoundaryClassFqns();
        var actualClasses = report.Assignments
            .Where(assignment => assignment.BatchId == "orchestration-routing-product-boundaries")
            .Select(assignment => assignment.TestClass.FullyQualifiedName)
            .Order(StringComparer.Ordinal)
            .ToArray();
        var manifestRow = Assert.Single(report.Rows, row => row.BatchId == "orchestration-routing-product-boundaries");
        var declaredTerms = manifestRow.Filter
            .Split('|')
            .Select(term => term["FullyQualifiedName~".Length..])
            .Order(StringComparer.Ordinal)
            .ToArray();

        AssertNoProblems(report);
        Assert.Equal(expectedClasses, actualClasses);
        Assert.Equal(expectedClasses, declaredTerms);
        AssertActiveWeakSnapshotEmpty(repoRoot);
        Assert.DoesNotContain("LlmFromScratch.Tests.ProjectTaskOrchestrationPipelineTests", actualClasses);
    }

    [Fact]
    public void ActualRepositoryOrchestrationRoutingProductBoundariesBatchRejectsRenameMissingExtraAndRemainderReturn()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var actualRepository = ActualRepositoryInventory.Value;
            var repoRoot = actualRepository.RepoRoot;
            var inventory = actualRepository.Inventory;
            var canonicalBatchesPath = Path.Combine(repoRoot, "tools", "test-batches", "batches.tsv");
            var text = File.ReadAllText(canonicalBatchesPath, Utf8NoBom);
            const string batchId = "orchestration-routing-product-boundaries";
            const string renamedBatchId = "renamed-orchestration-routing-product-boundaries";
            const string reflectionTerm = "|FullyQualifiedName~LlmFromScratch.Tests.ReflectionWiringTests";
            const string extraTerm = "|FullyQualifiedName~LlmFromScratch.Tests.ProjectTaskOrchestrationPipelineTests";

            // We build the inventory once: there are four corruptions of the TSV inside the method, and a new
            // walk of the repository for each corruption may hang the guard again.
            // All the bad scenarios look at one snapshot, so as to check only
            // the specific mutation of the batch file and not the changing live inventory.
            AssertOrchestrationBatchProblem(
                repoRoot,
                inventory,
                owner.RootPath,
                text.Replace(batchId, renamedBatchId, StringComparison.Ordinal),
                "orchestration_routing_product_boundaries_wrong_batch:");
            AssertOrchestrationBatchProblem(
                repoRoot,
                inventory,
                owner.RootPath,
                text.Replace(reflectionTerm, string.Empty, StringComparison.Ordinal),
                "orchestration_routing_product_boundaries_filter_missing_exact_class:");
            AssertOrchestrationBatchProblem(
                repoRoot,
                inventory,
                owner.RootPath,
                text.Replace(
                    "FullyQualifiedName~ThinClientApiContractTests\t7\ttrue",
                    "FullyQualifiedName~ThinClientApiContractTests" + extraTerm + "\t7\ttrue",
                    StringComparison.Ordinal),
                "orchestration_routing_product_boundaries_filter_unexpected_term:");

            var withoutNamedBatch = string.Join(
                '\n',
                text.Split('\n').Where(line => !line.Contains(batchId, StringComparison.Ordinal)));
            AssertOrchestrationBatchProblem(
                repoRoot,
                inventory,
                owner.RootPath,
                withoutNamedBatch + "\n",
                "orchestration_routing_product_boundaries_wrong_batch:");
        });

    [Fact]
    public void ActualRepositoryTestInfrastructureEvidenceMeasurementBatchHasExactFiveClasses()
    {
        var repoRoot = TestSuiteBatchManifest.FindRepositoryRoot();
        var report = TestSuiteBatchManifest.ValidateRepository(repoRoot);
        var expectedClasses = TestInfrastructureEvidenceMeasurementClassFqns();
        var actualClasses = report.Assignments
            .Where(assignment => assignment.BatchId == "test-infrastructure-evidence-measurement")
            .Select(assignment => assignment.TestClass.FullyQualifiedName)
            .Order(StringComparer.Ordinal)
            .ToArray();
        var manifestRow = Assert.Single(report.Rows, row => row.BatchId == "test-infrastructure-evidence-measurement");
        var declaredTerms = manifestRow.Filter
            .Split('|')
            .Select(term => term["FullyQualifiedName~".Length..])
            .Order(StringComparer.Ordinal)
            .ToArray();

        AssertNoProblems(report);
        Assert.Equal(expectedClasses, actualClasses);
        Assert.Equal(expectedClasses, declaredTerms);
        AssertActiveWeakSnapshotEmpty(repoRoot);
        Assert.DoesNotContain("LlmFromScratch.Tests.TopologyMutationFlowTests", actualClasses);

        var overrideRows = TestSuiteBatchManifest.ReadLeafModeOverrides(
            Path.Combine(repoRoot, "tools", "test-batches", "leaf-mode-overrides.tsv"),
            report.Rows);
        var overrideRow = Assert.Single(
            overrideRows.Rows,
            row => row.BatchId == "test-infrastructure-evidence-measurement");
        Assert.Equal("method-diagnostic", overrideRow.LeafMode);
    }

    [Fact]
    public void ActualRepositoryTestInfrastructureEvidenceMeasurementBatchRejectsRename()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var repoRoot = TestSuiteBatchManifest.FindRepositoryRoot();
            var canonicalBatchesPath = Path.Combine(repoRoot, "tools", "test-batches", "batches.tsv");
            var text = File.ReadAllText(canonicalBatchesPath, Utf8NoBom);
            const string batchId = "test-infrastructure-evidence-measurement";
            const string renamedBatchId = "renamed-test-infrastructure-evidence-measurement";

            AssertTestInfrastructureEvidenceMeasurementBatchProblem(
                repoRoot,
                owner.RootPath,
                text.Replace(batchId, renamedBatchId, StringComparison.Ordinal),
                "test_infrastructure_evidence_measurement_wrong_batch:");
        });

    [Fact]
    public void ActualRepositoryTestInfrastructureEvidenceMeasurementBatchRejectsMissingMeasurementClass()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var repoRoot = TestSuiteBatchManifest.FindRepositoryRoot();
            var canonicalBatchesPath = Path.Combine(repoRoot, "tools", "test-batches", "batches.tsv");
            var text = File.ReadAllText(canonicalBatchesPath, Utf8NoBom);
            const string measurementTerm = "|FullyQualifiedName~LlmFromScratch.Tests.MeasurementNoisePolicyTests";

            AssertTestInfrastructureEvidenceMeasurementBatchProblem(
                repoRoot,
                owner.RootPath,
                text.Replace(measurementTerm, string.Empty, StringComparison.Ordinal),
                "test_infrastructure_evidence_measurement_filter_missing_exact_class:");
        });

    [Fact]
    public void ActualRepositoryTestInfrastructureEvidenceMeasurementBatchRejectsUnexpectedTopologyClass()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var repoRoot = TestSuiteBatchManifest.FindRepositoryRoot();
            var canonicalBatchesPath = Path.Combine(repoRoot, "tools", "test-batches", "batches.tsv");
            var text = File.ReadAllText(canonicalBatchesPath, Utf8NoBom);
            const string extraTerm = "|FullyQualifiedName~LlmFromScratch.Tests.TopologyMutationFlowTests";

            AssertTestInfrastructureEvidenceMeasurementBatchProblem(
                repoRoot,
                owner.RootPath,
                text.Replace(
                    "FullyQualifiedName~LlmFromScratch.Tests.WorkLeftRagEvidenceIndexTests\t5\ttrue",
                    "FullyQualifiedName~LlmFromScratch.Tests.WorkLeftRagEvidenceIndexTests" + extraTerm + "\t5\ttrue",
                    StringComparison.Ordinal),
                "test_infrastructure_evidence_measurement_filter_unexpected_term:");
        });

    [Fact]
    public void ActualRepositoryTestInfrastructureEvidenceMeasurementBatchRejectsReturnToRemainder()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var repoRoot = TestSuiteBatchManifest.FindRepositoryRoot();
            var canonicalBatchesPath = Path.Combine(repoRoot, "tools", "test-batches", "batches.tsv");
            var text = File.ReadAllText(canonicalBatchesPath, Utf8NoBom);
            const string batchId = "test-infrastructure-evidence-measurement";

            var withoutNamedBatch = string.Join(
                '\n',
                text.Split('\n').Where(line => !line.Contains(batchId, StringComparison.Ordinal)));
            AssertTestInfrastructureEvidenceMeasurementBatchProblem(
                repoRoot,
                owner.RootPath,
                withoutNamedBatch + "\n",
                "test_infrastructure_evidence_measurement_wrong_batch:");
        });

    [Fact]
    public void ActualRepositoryTestInfrastructureEvidenceMeasurementBatchRejectsWrongLeafModeOverride()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var repoRoot = TestSuiteBatchManifest.FindRepositoryRoot();
            var canonicalBatchesPath = Path.Combine(repoRoot, "tools", "test-batches", "batches.tsv");
            var canonicalOverridePath = Path.Combine(repoRoot, "tools", "test-batches", "leaf-mode-overrides.tsv");
            var batchesText = File.ReadAllText(canonicalBatchesPath, Utf8NoBom);
            var overrideText = File.ReadAllText(canonicalOverridePath, Utf8NoBom);

            AssertTestInfrastructureEvidenceMeasurementOverrideProblem(
                repoRoot,
                owner.RootPath,
                batchesText,
                overrideText.Replace("method-diagnostic", "pack", StringComparison.Ordinal),
                "test_infrastructure_evidence_measurement_leaf_mode_override_wrong_mode:");
        });

    [Fact]
    public void ActualRepositoryTestInfrastructureEvidenceMeasurementBatchRejectsDuplicateLeafModeOverride()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var repoRoot = TestSuiteBatchManifest.FindRepositoryRoot();
            var canonicalBatchesPath = Path.Combine(repoRoot, "tools", "test-batches", "batches.tsv");
            var canonicalOverridePath = Path.Combine(repoRoot, "tools", "test-batches", "leaf-mode-overrides.tsv");
            var batchesText = File.ReadAllText(canonicalBatchesPath, Utf8NoBom);
            var overrideText = File.ReadAllText(canonicalOverridePath, Utf8NoBom);

            AssertTestInfrastructureEvidenceMeasurementOverrideProblem(
                repoRoot,
                owner.RootPath,
                batchesText,
                overrideText + overrideText.Split('\n').Last(line => line.Contains("test-infrastructure-evidence-measurement", StringComparison.Ordinal)) + "\n",
                "leaf_mode_override_duplicate_batch_id:test-infrastructure-evidence-measurement");
        });

    [Fact]
    public void ActualRepositoryTestInfrastructureEvidenceMeasurementBatchRejectsUnknownLeafModeOverride()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var repoRoot = TestSuiteBatchManifest.FindRepositoryRoot();
            var canonicalBatchesPath = Path.Combine(repoRoot, "tools", "test-batches", "batches.tsv");
            var canonicalOverridePath = Path.Combine(repoRoot, "tools", "test-batches", "leaf-mode-overrides.tsv");
            var batchesText = File.ReadAllText(canonicalBatchesPath, Utf8NoBom);
            var overrideText = File.ReadAllText(canonicalOverridePath, Utf8NoBom);

            AssertTestInfrastructureEvidenceMeasurementOverrideProblem(
                repoRoot,
                owner.RootPath,
                batchesText,
                overrideText.Replace("method-diagnostic", "made-up-mode", StringComparison.Ordinal),
                "leaf_mode_override_unknown_mode:test-infrastructure-evidence-measurement:made-up-mode");
        });

    [Fact]
    public void ActualRepositoryTestInfrastructureEvidenceMeasurementBatchRejectsUnknownLeafModeOverrideTarget()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var repoRoot = TestSuiteBatchManifest.FindRepositoryRoot();
            var canonicalBatchesPath = Path.Combine(repoRoot, "tools", "test-batches", "batches.tsv");
            var canonicalOverridePath = Path.Combine(repoRoot, "tools", "test-batches", "leaf-mode-overrides.tsv");
            var batchesText = File.ReadAllText(canonicalBatchesPath, Utf8NoBom);
            var overrideText = File.ReadAllText(canonicalOverridePath, Utf8NoBom);

            AssertTestInfrastructureEvidenceMeasurementOverrideProblem(
                repoRoot,
                owner.RootPath,
                batchesText,
                overrideText.Replace("test-infrastructure-evidence-measurement", "missing-target-batch", StringComparison.Ordinal),
                "leaf_mode_override_unknown_batch:missing-target-batch");
        });

    [Fact]
    public void ActualRepositoryServerOwnedReplayManifestAttestationBatchHasExactOneClass()
    {
        var actualRepository = ActualRepositoryInventory.Value;
        var repoRoot = actualRepository.RepoRoot;
        var report = TestSuiteBatchManifest.ValidateRepository(repoRoot, actualRepository.Inventory);
        var expectedClasses = ServerOwnedReplayManifestAttestationClassFqns();
        var actualClasses = report.Assignments
            .Where(assignment => assignment.BatchId == "server-owned-replay-manifest-attestation")
            .Select(assignment => assignment.TestClass.FullyQualifiedName)
            .Order(StringComparer.Ordinal)
            .ToArray();
        var manifestRow = Assert.Single(report.Rows, row => row.BatchId == "server-owned-replay-manifest-attestation");
        var declaredTerms = manifestRow.Filter
            .Split('|')
            .Select(term => term["FullyQualifiedName~".Length..].TrimEnd('.'))
            .Order(StringComparer.Ordinal)
            .ToArray();

        AssertNoProblems(report);
        Assert.Equal(expectedClasses, actualClasses);
        Assert.Equal(expectedClasses, declaredTerms);
        AssertActiveWeakSnapshotEmpty(repoRoot);
        Assert.All(manifestRow.Filter.Split('|'), term => Assert.EndsWith(".", term, StringComparison.Ordinal));
        Assert.DoesNotContain(
            "LlmFromScratch.Tests.ServerOwnedLogicalCapabilityReplayVerificationCompositionTestsLookalike",
            actualClasses);
    }

    [Fact]
    public void ActualRepositoryServerOwnedReplayManifestAttestationBatchRejectsRenameMissingExtraAssemblyAndRemainderReturn()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var actualRepository = ActualRepositoryInventory.Value;
            var repoRoot = actualRepository.RepoRoot;
            var canonicalBatchesPath = Path.Combine(repoRoot, "tools", "test-batches", "batches.tsv");
            var text = File.ReadAllText(canonicalBatchesPath, Utf8NoBom);
            const string batchId = "server-owned-replay-manifest-attestation";
            const string renamedBatchId = "renamed-server-owned-replay-manifest-attestation";
            const string serverOwnedTerm =
                "FullyQualifiedName~LlmFromScratch.Tests.ServerOwnedLogicalCapabilityReplayVerificationCompositionTests.";
            const string extraTerm =
                "|FullyQualifiedName~LlmFromScratch.Tests.ServerOwnedLogicalCapabilityReplayVerificationCompositionTestsLookalike.";
            const string canonicalDll = "Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll";
            const string wrongDll = "Tests/DesignConversion.ModelActivation.Tests/bin/Release/net9.0/DesignConversion.ModelActivation.Tests.dll";

            AssertServerOwnedReplayManifestAttestationBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                text.Replace(batchId, renamedBatchId, StringComparison.Ordinal),
                "server_owned_replay_manifest_attestation_wrong_batch:");
            AssertServerOwnedReplayManifestAttestationBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                text.Replace(serverOwnedTerm, serverOwnedTerm.Replace("Tests.", "Tests.Moved", StringComparison.Ordinal), StringComparison.Ordinal),
                "server_owned_replay_manifest_attestation_filter_missing_exact_class:");
            AssertServerOwnedReplayManifestAttestationBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                text.Replace(serverOwnedTerm + "\t5\ttrue", serverOwnedTerm + extraTerm + "\t5\ttrue", StringComparison.Ordinal),
                "server_owned_replay_manifest_attestation_filter_unexpected_term:");
            AssertServerOwnedReplayManifestAttestationBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                text.Replace(
                    batchId + "\tСерверная проверка replay и паспорта исполняемого manifest\t" + canonicalDll,
                    batchId + "\tСерверная проверка replay и паспорта исполняемого manifest\t" + wrongDll,
                    StringComparison.Ordinal),
                "server_owned_replay_manifest_attestation_wrong_dll:");

            var withoutNamedBatch = string.Join(
                '\n',
                text.Split('\n').Where(line => !line.Contains(batchId, StringComparison.Ordinal)));
            AssertServerOwnedReplayManifestAttestationBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                withoutNamedBatch + "\n",
                "server_owned_replay_manifest_attestation_wrong_batch:");
        });

    [Fact]
    public void ServerOwnedReplayManifestAttestationClassBoundaryRejectsSyntheticLookalikeWithoutAssigningItToBatch()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var repoRoot = owner.RootPath;
            var sources = ServerOwnedReplayManifestAttestationClassFqns()
                .Append("LlmFromScratch.Tests.ServerOwnedLogicalCapabilityReplayVerificationCompositionTestsLookalike")
                .Select(ClassSource);
            CreateTestProject(
                repoRoot,
                "Tests",
                "LlmFromScratch.Tests",
                string.Join('\n', sources));
            var batchesPath = Path.Combine(repoRoot, "tools", "test-batches", "batches.tsv");
            WriteText(
                batchesPath,
                Manifest(
                    Row(
                        "01",
                        "server-owned-replay-manifest-attestation",
                        "Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll",
                        ServerOwnedReplayManifestAttestationClassBoundaryFilter()),
                    Row("02", "remainder", "Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll", "*")));

            var report = TestSuiteBatchManifest.ValidateRepository(
                repoRoot,
                batchesPath,
                snapshotPath: null,
                options: TestSuiteBatchGuardOptions.Synthetic);
            var actualClasses = report.Assignments
                .Where(assignment => assignment.BatchId == "server-owned-replay-manifest-attestation")
                .Select(assignment => assignment.TestClass.FullyQualifiedName)
                .Order(StringComparer.Ordinal)
                .ToArray();

            AssertNoProblems(report);
            Assert.Equal(ServerOwnedReplayManifestAttestationClassFqns(), actualClasses);
            Assert.DoesNotContain(report.Assignments, assignment =>
                assignment.BatchId == "server-owned-replay-manifest-attestation" &&
                assignment.TestClass.FullyQualifiedName == "LlmFromScratch.Tests.ServerOwnedLogicalCapabilityReplayVerificationCompositionTestsLookalike");
        });

    [Fact]
    public void ActualRepositoryPhase08CommonUserTwoLegLifecycleBatchHasExactOneClass()
    {
        var actualRepository = ActualRepositoryInventory.Value;
        var repoRoot = actualRepository.RepoRoot;
        var report = TestSuiteBatchManifest.ValidateRepository(repoRoot, actualRepository.Inventory);
        var expectedClasses = Phase08CommonUserTwoLegLifecycleClassFqns();
        var actualClasses = report.Assignments
            .Where(assignment => assignment.BatchId == "phase08-common-user-two-leg-lifecycle")
            .Select(assignment => assignment.TestClass.FullyQualifiedName)
            .Order(StringComparer.Ordinal)
            .ToArray();
        var manifestRow = Assert.Single(report.Rows, row => row.BatchId == "phase08-common-user-two-leg-lifecycle");
        var declaredTerms = manifestRow.Filter
            .Split('|')
            .Select(term => term["FullyQualifiedName~".Length..].TrimEnd('.'))
            .Order(StringComparer.Ordinal)
            .ToArray();

        AssertNoProblems(report);
        Assert.Equal(expectedClasses, actualClasses);
        Assert.Equal(expectedClasses, declaredTerms);
        Assert.Equal(3, manifestRow.MinRows);
        AssertActiveWeakSnapshotEmpty(repoRoot);
        Assert.All(manifestRow.Filter.Split('|'), term => Assert.EndsWith(".", term, StringComparison.Ordinal));
        Assert.DoesNotContain(
            "LlmFromScratch.Tests.Phase08CommonUserTwoLegLifecycleTestsLookalike",
            actualClasses);
    }

    [Fact]
    public void ActualRepositoryPhase08CommonUserTwoLegLifecycleBatchRejectsRenameMissingExtraAssemblyAndRemainderReturn()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var actualRepository = ActualRepositoryInventory.Value;
            var repoRoot = actualRepository.RepoRoot;
            var canonicalBatchesPath = Path.Combine(repoRoot, "tools", "test-batches", "batches.tsv");
            var text = File.ReadAllText(canonicalBatchesPath, Utf8NoBom);
            const string batchId = "phase08-common-user-two-leg-lifecycle";
            const string renamedBatchId = "renamed-phase08-common-user-two-leg-lifecycle";
            const string phase08Term =
                "FullyQualifiedName~LlmFromScratch.Tests.Phase08CommonUserTwoLegLifecycleTests.";
            const string extraTerm =
                "|FullyQualifiedName~LlmFromScratch.Tests.Phase08CommonUserTwoLegLifecycleTestsLookalike.";
            const string canonicalDll = "Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll";
            const string wrongDll = "Tests/DesignConversion.ModelActivation.Tests/bin/Release/net9.0/DesignConversion.ModelActivation.Tests.dll";

            AssertPhase08CommonUserTwoLegLifecycleBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                text.Replace(batchId, renamedBatchId, StringComparison.Ordinal),
                "phase08_common_user_two_leg_lifecycle_wrong_batch:");
            AssertPhase08CommonUserTwoLegLifecycleBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                text.Replace(phase08Term, phase08Term.Replace("Tests.", "Tests.Moved", StringComparison.Ordinal), StringComparison.Ordinal),
                "phase08_common_user_two_leg_lifecycle_filter_missing_exact_class:");
            AssertPhase08CommonUserTwoLegLifecycleBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                text.Replace(phase08Term + "\t3\ttrue", phase08Term + extraTerm + "\t3\ttrue", StringComparison.Ordinal),
                "phase08_common_user_two_leg_lifecycle_filter_unexpected_term:");
            AssertPhase08CommonUserTwoLegLifecycleBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                text.Replace(
                    batchId + "\tPhase 08: переносимый профиль, одобренный обмен, продолжение обучения и доказательство отката\t" + canonicalDll,
                    batchId + "\tPhase 08: переносимый профиль, одобренный обмен, продолжение обучения и доказательство отката\t" + wrongDll,
                    StringComparison.Ordinal),
                "phase08_common_user_two_leg_lifecycle_wrong_dll:");

            var withoutNamedBatch = string.Join(
                '\n',
                text.Split('\n').Where(line => !line.Contains(batchId, StringComparison.Ordinal)));
            AssertPhase08CommonUserTwoLegLifecycleBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                withoutNamedBatch + "\n",
                "phase08_common_user_two_leg_lifecycle_wrong_batch:");
        });

    [Fact]
    public void Phase08CommonUserTwoLegLifecycleClassBoundaryRejectsSyntheticLookalikeWithoutAssigningItToBatch()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var repoRoot = owner.RootPath;
            var sources = Phase08CommonUserTwoLegLifecycleClassFqns()
                .Append("LlmFromScratch.Tests.Phase08CommonUserTwoLegLifecycleTestsLookalike")
                .Select(ClassSource);
            CreateTestProject(
                repoRoot,
                "Tests",
                "LlmFromScratch.Tests",
                string.Join('\n', sources));
            var batchesPath = Path.Combine(repoRoot, "tools", "test-batches", "batches.tsv");
            WriteText(
                batchesPath,
                Manifest(
                    Row(
                        "01",
                        "phase08-common-user-two-leg-lifecycle",
                        "Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll",
                        Phase08CommonUserTwoLegLifecycleClassBoundaryFilter()),
                    Row("02", "remainder", "Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll", "*")));

            var report = TestSuiteBatchManifest.ValidateRepository(
                repoRoot,
                batchesPath,
                snapshotPath: null,
                options: TestSuiteBatchGuardOptions.Synthetic);
            var actualClasses = report.Assignments
                .Where(assignment => assignment.BatchId == "phase08-common-user-two-leg-lifecycle")
                .Select(assignment => assignment.TestClass.FullyQualifiedName)
                .Order(StringComparer.Ordinal)
                .ToArray();

            AssertNoProblems(report);
            Assert.Equal(Phase08CommonUserTwoLegLifecycleClassFqns(), actualClasses);
            Assert.DoesNotContain(report.Assignments, assignment =>
                assignment.BatchId == "phase08-common-user-two-leg-lifecycle" &&
                assignment.TestClass.FullyQualifiedName == "LlmFromScratch.Tests.Phase08CommonUserTwoLegLifecycleTestsLookalike");
        });

    [Fact]
    public void ActualRepositorySingletonFlowNodeIdentityBatchHasExactOneClass()
    {
        var actualRepository = ActualRepositoryInventory.Value;
        var repoRoot = actualRepository.RepoRoot;
        var report = TestSuiteBatchManifest.ValidateRepository(repoRoot, actualRepository.Inventory);
        var expectedClasses = SingletonFlowNodeIdentityClassFqns();
        // The live inventory must assign to the singleton group only the class
        // that checks the shared flow/node objects and a repeated registration.
        var actualClasses = report.Assignments
            .Where(assignment => assignment.BatchId == "singleton-flow-node-identity")
            .Select(assignment => assignment.TestClass.FullyQualifiedName)
            .Order(StringComparer.Ordinal)
            .ToArray();
        var manifestRow = Assert.Single(report.Rows, row => row.BatchId == "singleton-flow-node-identity");
        // The TSV must name the same class by an explicit filter; we remove the dot only
        // for comparing the name of the class, the dot itself is checked separately below.
        var declaredTerms = manifestRow.Filter
            .Split('|')
            .Select(term => term["FullyQualifiedName~".Length..].TrimEnd('.'))
            .Order(StringComparer.Ordinal)
            .ToArray();

        AssertNoProblems(report);
        Assert.Equal(expectedClasses, actualClasses);
        Assert.Equal(expectedClasses, declaredTerms);
        Assert.Equal(4, manifestRow.MinRows);
        // The protected catalogue of retained models has received its own route:
        // the active list of classes without an exact address is now empty.
        AssertActiveWeakSnapshotEmpty(repoRoot);
        // The final dot separates the name of the needed class from similar names of the kind
        // SingletonIdentityTestsLookalike and keeps the launch within the boundary of the class.
        Assert.All(manifestRow.Filter.Split('|'), term => Assert.EndsWith(".", term, StringComparison.Ordinal));
        // A neighbouring or a similar class must not get into the short singleton group
        // only because of a matching beginning of the name.
        Assert.DoesNotContain(
            "LlmFromScratch.Tests.SingletonIdentityTestsLookalike",
            actualClasses);
    }

    [Fact]
    public void ActualRepositorySingletonFlowNodeIdentityBatchRejectsRenameMissingExtraAssemblyAndRemainderReturn()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var actualRepository = ActualRepositoryInventory.Value;
            var repoRoot = actualRepository.RepoRoot;
            var canonicalBatchesPath = Path.Combine(repoRoot, "tools", "test-batches", "batches.tsv");
            var text = File.ReadAllText(canonicalBatchesPath, Utf8NoBom);
            const string batchId = "singleton-flow-node-identity";
            const string renamedBatchId = "renamed-singleton-flow-node-identity";
            const string singletonTerm =
                "FullyQualifiedName~LlmFromScratch.Tests.SingletonIdentityTests.";
            const string extraTerm =
                "|FullyQualifiedName~LlmFromScratch.Tests.SingletonIdentityTestsLookalike.";
            const string canonicalDll = "Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll";
            const string wrongDll = "Tests/DesignConversion.ModelActivation.Tests/bin/Release/net9.0/DesignConversion.ModelActivation.Tests.dll";

            // Renaming the id imitates the loss of a human row: the class must not
            // quietly return to the residual bucket.
            AssertSingletonFlowNodeIdentityBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                text.Replace(batchId, renamedBatchId, StringComparison.Ordinal),
                "singleton_flow_node_identity_wrong_batch:");
            // Shifting the namespace removes the exact name of the class from the filter and must give
            // the failure "the needed class is not there" and not a green incomplete route.
            AssertSingletonFlowNodeIdentityBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                text.Replace(singletonTerm, singletonTerm.Replace("Tests.", "Tests.Moved", StringComparison.Ordinal), StringComparison.Ordinal),
                "singleton_flow_node_identity_filter_missing_exact_class:");
            // An added similar term checks that the neighbouring classes do not
            // widen the singleton group without a separate human decision.
            AssertSingletonFlowNodeIdentityBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                text.Replace(singletonTerm + "\t4\ttrue", singletonTerm + extraTerm + "\t4\ttrue", StringComparison.Ordinal),
                "singleton_flow_node_identity_filter_unexpected_term:");
            // The substitution of the DLL catches a move of the singleton class to a foreign assembly: the filter
            // must stay bound to the main test assembly.
            AssertSingletonFlowNodeIdentityBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                text.Replace(
                    batchId + "\tОбщие экземпляры потоков и узлов без повторной регистрации\t" + canonicalDll,
                    batchId + "\tОбщие экземпляры потоков и узлов без повторной регистрации\t" + wrongDll,
                    StringComparison.Ordinal),
                "singleton_flow_node_identity_wrong_dll:");

            // Deleting the whole row checks the most dangerous unnoticeable change: the class would again
            // end up in the wildcard remainder and would lose its separate short launch.
            var withoutNamedBatch = string.Join(
                '\n',
                text.Split('\n').Where(line => !line.Contains(batchId, StringComparison.Ordinal)));
            AssertSingletonFlowNodeIdentityBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                withoutNamedBatch + "\n",
                "singleton_flow_node_identity_wrong_batch:");
        });

    [Fact]
    public void SingletonFlowNodeIdentityClassBoundaryRejectsSyntheticLookalikeWithoutAssigningItToBatch()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var repoRoot = owner.RootPath;
            // The synthetic project contains the real singleton class and a similar
            // name next to it, in order to check precisely the boundary of the class and not the live file.
            var sources = SingletonFlowNodeIdentityClassFqns()
                .Append("LlmFromScratch.Tests.SingletonIdentityTestsLookalike")
                .Select(ClassSource);
            CreateTestProject(
                repoRoot,
                "Tests",
                "LlmFromScratch.Tests",
                string.Join('\n', sources));
            var batchesPath = Path.Combine(repoRoot, "tools", "test-batches", "batches.tsv");
            // The temporary ladder puts the singleton row before the remainder: if
            // the final dot is broken, the similar class will get into the first row.
            WriteText(
                batchesPath,
                Manifest(
                    Row(
                        "01",
                        "singleton-flow-node-identity",
                        "Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll",
                        SingletonFlowNodeIdentityClassBoundaryFilter()),
                    Row("02", "remainder", "Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll", "*")));

            // The snapshot is switched off deliberately: only the first-match
            // assignment by the filter is checked here and not the state of the live weak snapshot.
            var report = TestSuiteBatchManifest.ValidateRepository(
                repoRoot,
                batchesPath,
                snapshotPath: null,
                options: TestSuiteBatchGuardOptions.Synthetic);
            // We take only the assignment of the singleton group: a lookalike may go to
            // the remainder but must not widen the short group.
            var actualClasses = report.Assignments
                .Where(assignment => assignment.BatchId == "singleton-flow-node-identity")
                .Select(assignment => assignment.TestClass.FullyQualifiedName)
                .Order(StringComparer.Ordinal)
                .ToArray();

            AssertNoProblems(report);
            Assert.Equal(SingletonFlowNodeIdentityClassFqns(), actualClasses);
            Assert.DoesNotContain(report.Assignments, assignment =>
                assignment.BatchId == "singleton-flow-node-identity" &&
                assignment.TestClass.FullyQualifiedName == "LlmFromScratch.Tests.SingletonIdentityTestsLookalike");
        });

    [Fact]
    public void ActualRepositoryLogicalTopologyAndResultGapBatchHasExactTwoClasses()
    {
        var actualRepository = ActualRepositoryInventory.Value;
        var repoRoot = actualRepository.RepoRoot;
        var report = TestSuiteBatchManifest.ValidateRepository(repoRoot, actualRepository.Inventory);
        var expectedClasses = LogicalTopologyAndResultGapClassFqns();
        // This group must take only the twenty checks of the logical
        // structure: sixteen about the structure of flows and four about the hierarchy
        // of correcting a result.
        var actualClasses = report.Assignments
            .Where(assignment => assignment.BatchId == "logical-topology-and-result-gap")
            .Select(assignment => assignment.TestClass.FullyQualifiedName)
            .Order(StringComparer.Ordinal)
            .ToArray();
        var manifestRow = Assert.Single(report.Rows, row => row.BatchId == "logical-topology-and-result-gap");
        // The TSV keeps the full address of each class with the boundary of the name; without this
        // similar names could widen the short diagnostic launch.
        var declaredTerms = manifestRow.Filter
            .Split('|')
            .Select(term => term["FullyQualifiedName~".Length..].TrimEnd('.'))
            .Order(StringComparer.Ordinal)
            .ToArray();

        AssertNoProblems(report);
        Assert.Equal(expectedClasses, actualClasses);
        Assert.Equal(expectedClasses, declaredTerms);
        Assert.Equal(20, manifestRow.MinRows);
        // After the protected catalogue was set apart, the active list of classes without
        // an exact route is empty; this is not the size of the whole residual group.
        AssertActiveWeakSnapshotEmpty(repoRoot);
        // The final dot keeps the launch filter within the boundary of the full name
        // of the class and does not capture future similar classes.
        Assert.All(manifestRow.Filter.Split('|'), term => Assert.EndsWith(".", term, StringComparison.Ordinal));
        Assert.DoesNotContain("LlmFromScratch.Tests.TopologyMutationFlowTestsLookalike", actualClasses);
        Assert.DoesNotContain("ResultGapLogicalHierarchyTestsLookalike", actualClasses);
    }

    [Fact]
    public void ActualRepositoryLogicalTopologyAndResultGapBatchRejectsRenameMissingExtraAssemblyAndRemainderReturn()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var actualRepository = ActualRepositoryInventory.Value;
            var repoRoot = actualRepository.RepoRoot;
            var canonicalBatchesPath = Path.Combine(repoRoot, "tools", "test-batches", "batches.tsv");
            var text = File.ReadAllText(canonicalBatchesPath, Utf8NoBom);
            const string batchId = "logical-topology-and-result-gap";
            const string renamedBatchId = "renamed-logical-topology-and-result-gap";
            const string topologyTerm =
                "FullyQualifiedName~LlmFromScratch.Tests.TopologyMutationFlowTests.";
            const string resultGapTerm =
                "|FullyQualifiedName~ResultGapLogicalHierarchyTests.";
            const string extraTerm =
                "|FullyQualifiedName~LlmFromScratch.Tests.TopologyMutationFlowTestsLookalike.";
            const string canonicalDll = "Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll";
            const string wrongDll = "Tests/DesignConversion.ModelActivation.Tests/bin/Release/net9.0/DesignConversion.ModelActivation.Tests.dll";

            // Renaming the group's name checks that the two classes do not return
            // silently to the residual bucket under another human address.
            AssertLogicalTopologyAndResultGapBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                text.Replace(batchId, renamedBatchId, StringComparison.Ordinal),
                "logical_topology_and_result_gap_wrong_batch:");
            // Deleting one of the two terms must give an exact error
            // of an incomplete route and not a green launch on half of the meaning.
            AssertLogicalTopologyAndResultGapBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                text.Replace(resultGapTerm, string.Empty, StringComparison.Ordinal),
                "logical_topology_and_result_gap_filter_missing_exact_class:");
            // An extra similar term checks that the small group does not
            // turn into a hidden wildcard group.
            AssertLogicalTopologyAndResultGapBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                text.Replace(topologyTerm + resultGapTerm + "\t20\ttrue", topologyTerm + resultGapTerm + extraTerm + "\t20\ttrue", StringComparison.Ordinal),
                "logical_topology_and_result_gap_filter_unexpected_term:");
            // The DLL stays the main test assembly: moving the row to a foreign
            // assembly must break the check before the tests are launched.
            AssertLogicalTopologyAndResultGapBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                text.Replace(
                    batchId + "\tСтруктура потоков и иерархия исправления результата\t" + canonicalDll,
                    batchId + "\tСтруктура потоков и иерархия исправления результата\t" + wrongDll,
                    StringComparison.Ordinal),
                "logical_topology_and_result_gap_wrong_dll:");

            // Deleting the whole row catches the most dangerous unnoticeable change: both classes
            // would again receive the wildcard remainder instead of a short signal.
            var withoutNamedBatch = string.Join(
                '\n',
                text.Split('\n').Where(line => !line.Contains(batchId, StringComparison.Ordinal)));
            AssertLogicalTopologyAndResultGapBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                withoutNamedBatch + "\n",
                "logical_topology_and_result_gap_wrong_batch:");
        });

    [Fact]
    public void LogicalTopologyAndResultGapClassBoundaryRejectsSyntheticLookalikesWithoutAssigningThemToBatch()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var repoRoot = owner.RootPath;
            // The synthetic project holds both real classes and both similar
            // names side by side, in order to check precisely the dot as the boundary of the full
            // name of a class.
            CreateTestProject(
                repoRoot,
                "Tests",
                "LlmFromScratch.Tests",
                source: null);
            // Each synthetic class is written to a separate file: the auxiliary
            // function declares a namespace for the whole file, and two such
            // declarations in one file are not permissible.
            WriteText(
                Path.Combine(repoRoot, "Tests", "TopologyMutationFlowTests.cs"),
                ClassSource("LlmFromScratch.Tests.TopologyMutationFlowTests"));
            WriteText(
                Path.Combine(repoRoot, "Tests", "TopologyMutationFlowTestsLookalike.cs"),
                ClassSource("LlmFromScratch.Tests.TopologyMutationFlowTestsLookalike"));
            WriteText(
                Path.Combine(repoRoot, "Tests", "ResultGapLogicalHierarchyTests.cs"),
                ClassSource("ResultGapLogicalHierarchyTests"));
            WriteText(
                Path.Combine(repoRoot, "Tests", "ResultGapLogicalHierarchyTestsLookalike.cs"),
                ClassSource("ResultGapLogicalHierarchyTestsLookalike"));
            var batchesPath = Path.Combine(repoRoot, "tools", "test-batches", "batches.tsv");
            // The temporary ladder puts the new row before the remainder: if
            // the dot is broken, the similar class will get into this group.
            WriteText(
                batchesPath,
                Manifest(
                    Row(
                        "01",
                        "logical-topology-and-result-gap",
                        "Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll",
                        LogicalTopologyAndResultGapClassBoundaryFilter()),
                    Row("02", "remainder", "Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll", "*")));

            // The snapshot is deliberately switched off here: the first matching
            // assignment by the filter is checked and not the state of the live list of weak classes.
            var report = TestSuiteBatchManifest.ValidateRepository(
                repoRoot,
                batchesPath,
                snapshotPath: null,
                options: TestSuiteBatchGuardOptions.Synthetic);
            var actualClasses = report.Assignments
                .Where(assignment => assignment.BatchId == "logical-topology-and-result-gap")
                .Select(assignment => assignment.TestClass.FullyQualifiedName)
                .Order(StringComparer.Ordinal)
                .ToArray();

            AssertNoProblems(report);
            Assert.Equal(LogicalTopologyAndResultGapClassFqns(), actualClasses);
            Assert.DoesNotContain(report.Assignments, assignment =>
                assignment.BatchId == "logical-topology-and-result-gap" &&
                assignment.TestClass.FullyQualifiedName == "LlmFromScratch.Tests.TopologyMutationFlowTestsLookalike");
            Assert.DoesNotContain(report.Assignments, assignment =>
                assignment.BatchId == "logical-topology-and-result-gap" &&
                assignment.TestClass.FullyQualifiedName == "ResultGapLogicalHierarchyTestsLookalike");
        });

    [Fact]
    public void ActualRepositoryResultGapTrainingPairWriterBatchHasExactOneClass()
    {
        var actualRepository = ActualRepositoryInventory.Value;
        var repoRoot = actualRepository.RepoRoot;
        var report = TestSuiteBatchManifest.ValidateRepository(repoRoot, actualRepository.Inventory);
        var expectedClasses = ResultGapTrainingPairWriterClassFqns();
        // This group takes only the writing of anonymised pairs and corrections:
        // it does not launch the training of a model and does not prove the quality of training.
        var actualClasses = report.Assignments
            .Where(assignment => assignment.BatchId == "result-gap-training-pair-writer")
            .Select(assignment => assignment.TestClass.FullyQualifiedName)
            .Order(StringComparer.Ordinal)
            .ToArray();
        var manifestRow = Assert.Single(report.Rows, row => row.BatchId == "result-gap-training-pair-writer");
        AssertPairGraphBatchPriority(report, manifestRow, expectedOrder: "12");
        // The TSV keeps the full address of the class with a dot at the end; we remove the dot only
        // for comparing the name, the filter itself is checked separately below.
        var declaredTerms = manifestRow.Filter
            .Split('|')
            .Select(term => term["FullyQualifiedName~".Length..].TrimEnd('.'))
            .Order(StringComparer.Ordinal)
            .ToArray();

        AssertNoProblems(report);
        Assert.Equal(expectedClasses, actualClasses);
        Assert.Equal(expectedClasses, declaredTerms);
        Assert.Equal(6, manifestRow.MinRows);
        // The active list of classes without a route of their own is empty after
        // the catalogue of retained models received a separate row.
        AssertActiveWeakSnapshotEmpty(repoRoot);
        Assert.All(manifestRow.Filter.Split('|'), term => Assert.EndsWith(".", term, StringComparison.Ordinal));
        Assert.DoesNotContain("ResultGapPhase07DpoWriterTestsLookalike", actualClasses);
    }

    [Fact]
    public void ActualRepositoryResultGapTrainingPairWriterBatchRejectsRenameMissingExtraAssemblyAndRemainderReturn()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var actualRepository = ActualRepositoryInventory.Value;
            var repoRoot = actualRepository.RepoRoot;
            var canonicalBatchesPath = Path.Combine(repoRoot, "tools", "test-batches", "batches.tsv");
            var text = File.ReadAllText(canonicalBatchesPath, Utf8NoBom);
            const string batchId = "result-gap-training-pair-writer";
            const string renamedBatchId = "renamed-result-gap-training-pair-writer";
            const string writerTerm = "FullyQualifiedName~ResultGapPhase07DpoWriterTests.";
            const string extraTerm = "|FullyQualifiedName~ResultGapPhase07DpoWriterTestsLookalike.";
            const string canonicalDll = "Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll";
            const string wrongDll = "Tests/DesignConversion.ModelActivation.Tests/bin/Release/net9.0/DesignConversion.ModelActivation.Tests.dll";

            // The loss of the group's name must not quietly return the writing of pairs to the remainder:
            // the route needs a human address of its own.
            AssertResultGapTrainingPairWriterBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                text.Replace(batchId, renamedBatchId, StringComparison.Ordinal),
                "result_gap_training_pair_writer_wrong_batch:");
            // Shifting the term checks that the route is not considered valid without
            // the exact class of writing anonymised pairs.
            AssertResultGapTrainingPairWriterBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                text.Replace(writerTerm, writerTerm.Replace("Tests", "TestsMoved", StringComparison.Ordinal), StringComparison.Ordinal),
                "result_gap_training_pair_writer_filter_missing_exact_class:");
            // A similar name next to it must be a separate decision and not a hidden
            // widening of the short group of writing pairs.
            AssertResultGapTrainingPairWriterBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                text.Replace(writerTerm + "\t6\ttrue", writerTerm + extraTerm + "\t6\ttrue", StringComparison.Ordinal),
                "result_gap_training_pair_writer_filter_unexpected_term:");
            // The DLL is fixed to the main test assembly; moving the row to
            // another assembly breaks the map before the tests are launched.
            AssertResultGapTrainingPairWriterBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                text.Replace(
                    batchId + "\tЗапись обезличенных обучающих пар и исправлений\t" + canonicalDll,
                    batchId + "\tЗапись обезличенных обучающих пар и исправлений\t" + wrongDll,
                    StringComparison.Ordinal),
                "result_gap_training_pair_writer_wrong_dll:");
            // The ladder must see the exact row before the wide orchestration
            // group: otherwise the launch filter of the wide row will have time to exclude
            // a part of the targeted launch before the exact class name.
            AssertResultGapTrainingPairWriterBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                MoveBatchLineAfterBatch(text, batchId, "orchestration-skills-wiki"),
                "result_gap_training_pair_writer_priority_after_broad_batch:");

            // Deleting the whole row catches the return of the writing of pairs to the common residual group:
            // this class has already received a separate route.
            var withoutNamedBatch = string.Join(
                '\n',
                text.Split('\n').Where(line => !line.Contains(batchId, StringComparison.Ordinal)));
            AssertResultGapTrainingPairWriterBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                withoutNamedBatch + "\n",
                "result_gap_training_pair_writer_wrong_batch:");
        });

    [Fact]
    public void ResultGapTrainingPairWriterClassBoundaryRejectsSyntheticLookalikeWithoutAssigningItToBatch()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var repoRoot = owner.RootPath;
            CreateTestProject(
                repoRoot,
                "Tests",
                "LlmFromScratch.Tests",
                source: null);
            // The real class and the similar name are written to different .cs files:
            // this way it is precisely the boundary of the class name that is checked.
            WriteText(
                Path.Combine(repoRoot, "Tests", "ResultGapPhase07DpoWriterTests.cs"),
                ClassSource("ResultGapPhase07DpoWriterTests"));
            WriteText(
                Path.Combine(repoRoot, "Tests", "ResultGapPhase07DpoWriterTestsLookalike.cs"),
                ClassSource("ResultGapPhase07DpoWriterTestsLookalike"));
            var batchesPath = Path.Combine(repoRoot, "tools", "test-batches", "batches.tsv");
            // The temporary ladder puts the writing of pairs before the remainder: without the dot at
            // the end the similar name would get into this group.
            WriteText(
                batchesPath,
                Manifest(
                    Row(
                        "01",
                        "result-gap-training-pair-writer",
                        "Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll",
                        ResultGapTrainingPairWriterClassBoundaryFilter()),
                    Row("02", "orchestration-skills-wiki", "Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll", "FullyQualifiedName~Orchestration"),
                    Row("03", "remainder", "Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll", "*")));

            var report = TestSuiteBatchManifest.ValidateRepository(
                repoRoot,
                batchesPath,
                snapshotPath: null,
                options: TestSuiteBatchGuardOptions.Synthetic);
            var actualClasses = report.Assignments
                .Where(assignment => assignment.BatchId == "result-gap-training-pair-writer")
                .Select(assignment => assignment.TestClass.FullyQualifiedName)
                .Order(StringComparer.Ordinal)
                .ToArray();

            AssertNoProblems(report);
            Assert.Equal(ResultGapTrainingPairWriterClassFqns(), actualClasses);
            Assert.DoesNotContain(report.Assignments, assignment =>
                assignment.BatchId == "result-gap-training-pair-writer" &&
                assignment.TestClass.FullyQualifiedName == "ResultGapPhase07DpoWriterTestsLookalike");
        });

    [Fact]
    public void ActualRepositorySingleCombinationGraphRunnerBatchHasExactOneClass()
    {
        var actualRepository = ActualRepositoryInventory.Value;
        var repoRoot = actualRepository.RepoRoot;
        var report = TestSuiteBatchManifest.ValidateRepository(repoRoot, actualRepository.Inventory);
        var expectedClasses = SingleCombinationGraphRunnerClassFqns();
        // This group takes only the launch of one graph variant with cancellation and
        // a time limit; the writing of pairs and the training of a model stay outside its meaning.
        var actualClasses = report.Assignments
            .Where(assignment => assignment.BatchId == "single-combination-graph-runner")
            .Select(assignment => assignment.TestClass.FullyQualifiedName)
            .Order(StringComparer.Ordinal)
            .ToArray();
        var manifestRow = Assert.Single(report.Rows, row => row.BatchId == "single-combination-graph-runner");
        AssertPairGraphBatchPriority(report, manifestRow, expectedOrder: "13");
        // We compare only the class name without the final dot; the presence of the dot in
        // the live filter is checked below by a separate test.
        var declaredTerms = manifestRow.Filter
            .Split('|')
            .Select(term => term["FullyQualifiedName~".Length..].TrimEnd('.'))
            .Order(StringComparer.Ordinal)
            .ToArray();

        AssertNoProblems(report);
        Assert.Equal(expectedClasses, actualClasses);
        Assert.Equal(expectedClasses, declaredTerms);
        Assert.Equal(18, manifestRow.MinRows);
        // Fourteen ordinary tests and two tests with two sets of input
        // data give 18 executions; this is not the number of methods in the source.
        AssertActiveWeakSnapshotEmpty(repoRoot);
        Assert.All(manifestRow.Filter.Split('|'), term => Assert.EndsWith(".", term, StringComparison.Ordinal));
        Assert.DoesNotContain("SingleCombinationGraphCandidateRunnerTestsLookalike", actualClasses);
    }

    [Fact]
    public void ActualRepositorySingleCombinationGraphRunnerBatchRejectsRenameMissingExtraAssemblyAndRemainderReturn()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var actualRepository = ActualRepositoryInventory.Value;
            var repoRoot = actualRepository.RepoRoot;
            var canonicalBatchesPath = Path.Combine(repoRoot, "tools", "test-batches", "batches.tsv");
            var text = File.ReadAllText(canonicalBatchesPath, Utf8NoBom);
            const string batchId = "single-combination-graph-runner";
            const string renamedBatchId = "renamed-single-combination-graph-runner";
            const string runnerTerm = "FullyQualifiedName~SingleCombinationGraphCandidateRunnerTests.";
            const string extraTerm = "|FullyQualifiedName~SingleCombinationGraphCandidateRunnerTestsLookalike.";
            const string canonicalDll = "Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll";
            const string wrongDll = "Tests/DesignConversion.ModelActivation.Tests/bin/Release/net9.0/DesignConversion.ModelActivation.Tests.dll";

            // Renaming the group must not make the execution of the graph a part
            // of the common residual group or of someone else's human route.
            AssertSingleCombinationGraphRunnerBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                text.Replace(batchId, renamedBatchId, StringComparison.Ordinal),
                "single_combination_graph_runner_wrong_batch:");
            // Without the exact class of the graph execution the group has no meaning, even if
            // the other rows of the TSV are valid.
            AssertSingleCombinationGraphRunnerBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                text.Replace(runnerTerm, runnerTerm.Replace("Tests", "TestsMoved", StringComparison.Ordinal), StringComparison.Ordinal),
                "single_combination_graph_runner_filter_missing_exact_class:");
            // A similar name must not widen the group of one graph variant:
            // it needs a separate route or a deliberate inclusion.
            AssertSingleCombinationGraphRunnerBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                text.Replace(runnerTerm + "\t18\ttrue", runnerTerm + extraTerm + "\t18\ttrue", StringComparison.Ordinal),
                "single_combination_graph_runner_filter_unexpected_term:");
            // The row belongs to the main test assembly and not to the assembly of
            // enabling the design conversion model.
            AssertSingleCombinationGraphRunnerBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                text.Replace(
                    batchId + "\tВыполнение одного варианта графа с отменой и ограничением времени\t" + canonicalDll,
                    batchId + "\tВыполнение одного варианта графа с отменой и ограничением времени\t" + wrongDll,
                    StringComparison.Ordinal),
                "single_combination_graph_runner_wrong_dll:");
            // This negative copy repeats the defect that was found: the exact row
            // stands after the wide orchestration group, and the first match can already
            // cut off a method with "Orchestration" in its name.
            AssertSingleCombinationGraphRunnerBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                MoveBatchLineAfterBatch(text, batchId, "orchestration-skills-wiki"),
                "single_combination_graph_runner_priority_after_broad_batch:");

            // Deleting the whole row proves that the execution of the graph must not
            // quietly return to the common residual group M-Z.
            var withoutNamedBatch = string.Join(
                '\n',
                text.Split('\n').Where(line => !line.Contains(batchId, StringComparison.Ordinal)));
            AssertSingleCombinationGraphRunnerBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                withoutNamedBatch + "\n",
                "single_combination_graph_runner_wrong_batch:");
        });

    [Fact]
    public void SingleCombinationGraphRunnerClassBoundaryRejectsSyntheticLookalikeWithoutAssigningItToBatch()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var repoRoot = owner.RootPath;
            CreateTestProject(
                repoRoot,
                "Tests",
                "LlmFromScratch.Tests",
                source: null);
            // The real class and the similar name are written to different .cs files: this way
            // the synthetic project repeats the real boundary of the sources.
            WriteText(
                Path.Combine(repoRoot, "Tests", "SingleCombinationGraphCandidateRunnerTests.cs"),
                ClassSource("SingleCombinationGraphCandidateRunnerTests"));
            WriteText(
                Path.Combine(repoRoot, "Tests", "SingleCombinationGraphCandidateRunnerTestsLookalike.cs"),
                ClassSource("SingleCombinationGraphCandidateRunnerTestsLookalike"));
            var batchesPath = Path.Combine(repoRoot, "tools", "test-batches", "batches.tsv");
            // The row of the graph execution stands before the remainder: we check that the dot
            // keeps the group on one class.
            WriteText(
                batchesPath,
                Manifest(
                    Row(
                        "01",
                        "single-combination-graph-runner",
                        "Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll",
                        SingleCombinationGraphRunnerClassBoundaryFilter()),
                    Row("02", "orchestration-skills-wiki", "Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll", "FullyQualifiedName~Orchestration"),
                    Row("03", "remainder", "Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll", "*")));

            var report = TestSuiteBatchManifest.ValidateRepository(
                repoRoot,
                batchesPath,
                snapshotPath: null,
                options: TestSuiteBatchGuardOptions.Synthetic);
            var actualClasses = report.Assignments
                .Where(assignment => assignment.BatchId == "single-combination-graph-runner")
                .Select(assignment => assignment.TestClass.FullyQualifiedName)
                .Order(StringComparer.Ordinal)
                .ToArray();

            AssertNoProblems(report);
            Assert.Equal(SingleCombinationGraphRunnerClassFqns(), actualClasses);
            Assert.DoesNotContain(report.Assignments, assignment =>
                assignment.BatchId == "single-combination-graph-runner" &&
                assignment.TestClass.FullyQualifiedName == "SingleCombinationGraphCandidateRunnerTestsLookalike");
        });

    [Fact]
    public void ActualRepositoryRetainedDomainModelRegistryBatchHasExactOneClass()
    {
        var actualRepository = ActualRepositoryInventory.Value;
        var repoRoot = actualRepository.RepoRoot;
        var report = TestSuiteBatchManifest.ValidateRepository(repoRoot, actualRepository.Inventory);
        var expectedClasses = RetainedDomainModelRegistryClassFqns();
        // The catalogue of retained models is checked separately from the safety
        // remainder: the portable rows are launched, while the Windows-only rows
        // stay an honest NotExecuted debt of the platform.
        var actualClasses = report.Assignments
            .Where(assignment => assignment.BatchId == "retained-domain-model-registry")
            .Select(assignment => assignment.TestClass.FullyQualifiedName)
            .Order(StringComparer.Ordinal)
            .ToArray();
        var manifestRow = Assert.Single(report.Rows, row => row.BatchId == "retained-domain-model-registry");
        var declaredTerms = manifestRow.Filter
            .Split('|')
            .Select(term => term["FullyQualifiedName~".Length..].TrimEnd('.'))
            .Order(StringComparer.Ordinal)
            .ToArray();

        AssertNoProblems(report);
        Assert.Equal("29", manifestRow.Order);
        Assert.Equal(expectedClasses, actualClasses);
        Assert.Equal(expectedClasses, declaredTerms);
        Assert.Equal(42, manifestRow.MinRows);
        AssertActiveWeakSnapshotEmpty(repoRoot);
        Assert.All(manifestRow.Filter.Split('|'), term => Assert.EndsWith(".", term, StringComparison.Ordinal));
        Assert.DoesNotContain("RetainedDomainModelRegistryTestsLookalike", actualClasses);
    }

    [Fact]
    public void ActualRepositoryRetainedDomainModelRegistryBatchRejectsRenameMissingExtraAssemblyAndRemainderReturn()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var actualRepository = ActualRepositoryInventory.Value;
            var repoRoot = actualRepository.RepoRoot;
            var canonicalBatchesPath = Path.Combine(repoRoot, "tools", "test-batches", "batches.tsv");
            var text = File.ReadAllText(canonicalBatchesPath, Utf8NoBom);
            const string batchId = "retained-domain-model-registry";
            const string renamedBatchId = "renamed-retained-domain-model-registry";
            const string registryTerm = "FullyQualifiedName~RetainedDomainModelRegistryTests.";
            const string extraTerm = "|FullyQualifiedName~RetainedDomainModelRegistryTestsLookalike.";
            const string canonicalDll = "Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll";
            const string wrongDll = "Tests/DesignConversion.ModelActivation.Tests/bin/Release/net9.0/DesignConversion.ModelActivation.Tests.dll";

            // Renaming the group must not return the protected catalogue to
            // the safety remainder under another address.
            AssertRetainedDomainModelRegistryBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                text.Replace(batchId, renamedBatchId, StringComparison.Ordinal),
                "retained_domain_model_registry_wrong_batch:");
            // Without the exact class name the group does not confirm the protected catalogue
            // of retained models.
            AssertRetainedDomainModelRegistryBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                text.Replace(registryTerm, registryTerm.Replace("Tests", "TestsMoved", StringComparison.Ordinal), StringComparison.Ordinal),
                "retained_domain_model_registry_filter_missing_exact_class:");
            // A similar name next to it must receive a separate decision and must not
            // widen the short route of the protected catalogue.
            AssertRetainedDomainModelRegistryBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                text.Replace(registryTerm + "\t42\ttrue", registryTerm + extraTerm + "\t42\ttrue", StringComparison.Ordinal),
                "retained_domain_model_registry_filter_unexpected_term:");
            // The main test assembly pins the real runtime rows of this
            // group; a foreign DLL breaks the map before the tests are launched.
            AssertRetainedDomainModelRegistryBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                text.Replace(
                    batchId + "\tЗащищённый каталог сохраняемых моделей\t" + canonicalDll,
                    batchId + "\tЗащищённый каталог сохраняемых моделей\t" + wrongDll,
                    StringComparison.Ordinal),
                "retained_domain_model_registry_wrong_dll:");

            // Deleting the whole row catches the return of the last weak class to
            // the wildcard remainder: the active weak snapshot is already empty.
            var withoutNamedBatch = string.Join(
                '\n',
                text.Split('\n').Where(line => !line.Contains(batchId, StringComparison.Ordinal)));
            AssertRetainedDomainModelRegistryBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                withoutNamedBatch + "\n",
                "retained_domain_model_registry_wrong_batch:");
        });

    [Fact]
    public void RetainedDomainModelRegistryClassBoundaryRejectsSyntheticLookalikeWithoutAssigningItToBatch()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var repoRoot = owner.RootPath;
            CreateTestProject(
                repoRoot,
                "Tests",
                "LlmFromScratch.Tests",
                source: null);
            // The global class and the similar name are written to separate files: this way
            // it is precisely the boundary of the class name that is checked and not the namespace of the file.
            WriteText(
                Path.Combine(repoRoot, "Tests", "RetainedDomainModelRegistryTests.cs"),
                ClassSource("RetainedDomainModelRegistryTests"));
            WriteText(
                Path.Combine(repoRoot, "Tests", "RetainedDomainModelRegistryTestsLookalike.cs"),
                ClassSource("RetainedDomainModelRegistryTestsLookalike"));
            var batchesPath = Path.Combine(repoRoot, "tools", "test-batches", "batches.tsv");
            // The row of the protected catalogue stands before the remainder: the dot at the end
            // keeps the route on one real class.
            WriteText(
                batchesPath,
                Manifest(
                    Row(
                        "01",
                        "retained-domain-model-registry",
                        "Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll",
                        RetainedDomainModelRegistryClassBoundaryFilter()),
                    Row("02", "remainder", "Tests/bin/Release/net9.0/LlmFromScratch.Tests.dll", "*")));

            var report = TestSuiteBatchManifest.ValidateRepository(
                repoRoot,
                batchesPath,
                snapshotPath: null,
                options: TestSuiteBatchGuardOptions.Synthetic);
            var actualClasses = report.Assignments
                .Where(assignment => assignment.BatchId == "retained-domain-model-registry")
                .Select(assignment => assignment.TestClass.FullyQualifiedName)
                .Order(StringComparer.Ordinal)
                .ToArray();

            AssertNoProblems(report);
            Assert.Equal(RetainedDomainModelRegistryClassFqns(), actualClasses);
            Assert.DoesNotContain(report.Assignments, assignment =>
                assignment.BatchId == "retained-domain-model-registry" &&
                assignment.TestClass.FullyQualifiedName == "RetainedDomainModelRegistryTestsLookalike");
        });

    [Fact]
    public void ActualRepositoryModelActivationBatchHasExactSixClasses()
    {
        var actualRepository = ActualRepositoryInventory.Value;
        var repoRoot = actualRepository.RepoRoot;
        var report = TestSuiteBatchManifest.ValidateRepository(repoRoot, actualRepository.Inventory);
        var expectedClasses = ModelActivationClassFqns();
        var actualClasses = report.Assignments
            .Where(assignment => assignment.BatchId == "model-activation")
            .Select(assignment => assignment.TestClass.FullyQualifiedName)
            .Order(StringComparer.Ordinal)
            .ToArray();
        var manifestRow = Assert.Single(report.Rows, row => row.BatchId == "model-activation");
        var declaredTerms = manifestRow.Filter
            .Split('|')
            .Select(term => term["FullyQualifiedName~".Length..].TrimEnd('.'))
            .Order(StringComparer.Ordinal)
            .ToArray();

        AssertNoProblems(report);
        Assert.Equal(expectedClasses, actualClasses);
        Assert.Equal(expectedClasses, declaredTerms);
        AssertActiveWeakSnapshotEmpty(repoRoot);
        Assert.All(manifestRow.Filter.Split('|'), term => Assert.EndsWith(".", term, StringComparison.Ordinal));
        Assert.DoesNotContain("DesignConversionHumanApprovalTestsLookalike", actualClasses);
    }

    [Fact]
    public void ActualRepositoryModelActivationBatchRejectsRenameMissingExtraAndAssemblyRowRemoval()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var actualRepository = ActualRepositoryInventory.Value;
            var repoRoot = actualRepository.RepoRoot;
            var canonicalBatchesPath = Path.Combine(repoRoot, "tools", "test-batches", "batches.tsv");
            var text = File.ReadAllText(canonicalBatchesPath, Utf8NoBom);
            const string batchId = "model-activation";
            const string renamedBatchId = "renamed-model-activation";
            const string humanApprovalTerm = "|FullyQualifiedName~DesignConversionHumanApprovalTests.";
            const string extraTerm = "|FullyQualifiedName~DesignConversionHumanApprovalTestsLookalike.";

            AssertModelActivationBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                text.Replace(batchId, renamedBatchId, StringComparison.Ordinal),
                "model_activation_wrong_batch:");
            AssertModelActivationBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                text.Replace(humanApprovalTerm, string.Empty, StringComparison.Ordinal),
                "model_activation_filter_missing_exact_class:");
            AssertModelActivationBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                text.Replace(
                    "FullyQualifiedName~DesignConversionModelActivationRouteRuntimeTests.\t6\ttrue",
                    "FullyQualifiedName~DesignConversionModelActivationRouteRuntimeTests." + extraTerm + "\t6\ttrue",
                    StringComparison.Ordinal),
                "model_activation_filter_unexpected_term:");

            var withoutNamedBatch = string.Join(
                '\n',
                text.Split('\n').Where(line => !line.Contains(batchId, StringComparison.Ordinal)));
            AssertModelActivationBatchProblem(
                repoRoot,
                actualRepository.Inventory,
                owner.RootPath,
                withoutNamedBatch + "\n",
                "batch_manifest_missing_test_assembly:Tests/DesignConversion.ModelActivation.Tests/bin/Release/net9.0/DesignConversion.ModelActivation.Tests.dll");
        });

    [Fact]
    public void ModelActivationClassBoundaryRejectsSyntheticLookalikeWithoutAssigningItToBatch()
        => TestOwnedOutputRoot.Run(owner =>
        {
            var repoRoot = owner.RootPath;
            var sources = ModelActivationClassFqns()
                .Append("DesignConversionHumanApprovalTestsLookalike")
                .Select(ClassSource);
            CreateTestProject(
                repoRoot,
                Path.Combine("Tests", "DesignConversion.ModelActivation.Tests"),
                "DesignConversion.ModelActivation.Tests",
                string.Join('\n', sources));
            var batchesPath = Path.Combine(repoRoot, "tools", "test-batches", "batches.tsv");
            WriteText(
                batchesPath,
                Manifest(Row(
                    "01",
                    "model-activation",
                    "Tests/DesignConversion.ModelActivation.Tests/bin/Release/net9.0/DesignConversion.ModelActivation.Tests.dll",
                    ModelActivationClassBoundaryFilter())));

            var report = TestSuiteBatchManifest.ValidateRepository(
                repoRoot,
                batchesPath,
                snapshotPath: null,
                options: TestSuiteBatchGuardOptions.Synthetic);
            var actualClasses = report.Assignments
                .Where(assignment => assignment.BatchId == "model-activation")
                .Select(assignment => assignment.TestClass.FullyQualifiedName)
                .Order(StringComparer.Ordinal)
                .ToArray();

            Assert.Equal(ModelActivationClassFqns(), actualClasses);
            Assert.DoesNotContain(report.Assignments, assignment =>
                assignment.BatchId == "model-activation" &&
                assignment.TestClass.FullyQualifiedName == "DesignConversionHumanApprovalTestsLookalike");
            Assert.Contains(report.Problems, problem =>
                problem.StartsWith(
                    "batch_manifest_unassigned_class:Tests/DesignConversion.ModelActivation.Tests/bin/Release/net9.0/DesignConversion.ModelActivation.Tests.dll|DesignConversionHumanApprovalTestsLookalike",
                    StringComparison.Ordinal));
        });

    private static void AssertSnapshotProblem(
        string repoRoot,
        string batchesPath,
        string snapshotPath,
        string snapshotText,
        string expectedPrefix)
    {
        WriteText(snapshotPath, snapshotText);
        var report = TestSuiteBatchManifest.ValidateRepository(
            repoRoot,
            batchesPath,
            snapshotPath,
            options: TestSuiteBatchGuardOptions.Synthetic with { RequireSnapshot = true });

        Assert.Contains(report.Problems, problem => problem.StartsWith(expectedPrefix, StringComparison.Ordinal));
    }

    private static void AssertOrchestrationBatchProblem(
        string repoRoot,
        TestSuiteBatchRepositoryInventory inventory,
        string tempRoot,
        string batchesText,
        string expectedPrefix)
    {
        var mutatedBatchesPath = Path.Combine(tempRoot, Guid.NewGuid() + "-batches.tsv");

        // We mutate only a copy of the TSV: the live file stays the proof of
        // a good route, while the bad scenario must fail next to it.
        WriteText(mutatedBatchesPath, batchesText);
        var report = TestSuiteBatchManifest.ValidateRepository(repoRoot, inventory, mutatedBatchesPath);

        Assert.Contains(report.Problems, problem => problem.StartsWith(expectedPrefix, StringComparison.Ordinal));
    }

    private static void AssertDesignConversionLiveLocalServerMethodDiagnosticBatchProblem(
        string repoRoot,
        TestSuiteBatchRepositoryInventory inventory,
        string tempRoot,
        string batchesText,
        string expectedPrefix)
    {
        var mutatedBatchesPath = Path.Combine(tempRoot, Guid.NewGuid() + "-batches.tsv");

        // We check only a temporary copy of the TSV: the live row stays a good
        // contract, while each corruption proves a separate refusal before the server is launched.
        WriteText(mutatedBatchesPath, batchesText);
        var report = TestSuiteBatchManifest.ValidateRepository(repoRoot, inventory, mutatedBatchesPath);

        Assert.Contains(report.Problems, problem => problem.StartsWith(expectedPrefix, StringComparison.Ordinal));
    }

    private static void AssertDesignConversionLiveLocalServerMethodDiagnosticOverrideProblem(
        string repoRoot,
        TestSuiteBatchRepositoryInventory inventory,
        string tempRoot,
        string batchesText,
        string overrideText,
        string expectedPrefix)
    {
        var mutatedBatchesPath = Path.Combine(tempRoot, Guid.NewGuid() + "-batches.tsv");
        var mutatedOverridePath = Path.Combine(tempRoot, Guid.NewGuid() + "-leaf-mode-overrides.tsv");

        // The override is mandatory precisely for a new slow class: without the mode
        // "one method" a long portion may again lose the neighbouring results.
        WriteText(mutatedBatchesPath, batchesText);
        WriteText(mutatedOverridePath, overrideText);
        var report = TestSuiteBatchManifest.ValidateRepository(
            repoRoot,
            inventory,
            mutatedBatchesPath,
            leafModeOverridesPath: mutatedOverridePath);

        Assert.Contains(report.Problems, problem => problem.StartsWith(expectedPrefix, StringComparison.Ordinal));
    }

    private static void AssertDesignConversionDpoStorageOverrideProblem(
        string repoRoot,
        TestSuiteBatchRepositoryInventory inventory,
        string tempRoot,
        string batchesText,
        string overrideText,
        string expectedPrefix)
    {
        var mutatedBatchesPath = Path.Combine(tempRoot, Guid.NewGuid() + "-batches.tsv");
        var mutatedOverridePath = Path.Combine(tempRoot, Guid.NewGuid() + "-leaf-mode-overrides.tsv");

        // Dividing the store by methods is a targeted exception for one class
        // inside an existing group; the temporary settings file proves that
        // a foreign group cannot receive this mode by a simple edit of the TSV.
        WriteText(mutatedBatchesPath, batchesText);
        WriteText(mutatedOverridePath, overrideText);
        var report = TestSuiteBatchManifest.ValidateRepository(
            repoRoot,
            inventory,
            mutatedBatchesPath,
            leafModeOverridesPath: mutatedOverridePath);

        Assert.Contains(report.Problems, problem => problem.StartsWith(expectedPrefix, StringComparison.Ordinal));
    }

    private static void AssertTestInfrastructureEvidenceMeasurementBatchProblem(
        string repoRoot,
        string tempRoot,
        string batchesText,
        string expectedPrefix)
    {
        var mutatedBatchesPath = Path.Combine(tempRoot, Guid.NewGuid() + "-batches.tsv");

        // The bad scenario lives only in a temporary copy of the TSV: the current
        // ladder stays the reference, and the guard proves its sensitivity.
        WriteText(mutatedBatchesPath, batchesText);
        var report = TestSuiteBatchManifest.ValidateRepository(repoRoot, mutatedBatchesPath);

        Assert.Contains(report.Problems, problem => problem.StartsWith(expectedPrefix, StringComparison.Ordinal));
    }

    private static void AssertTestInfrastructureEvidenceMeasurementOverrideProblem(
        string repoRoot,
        string tempRoot,
        string batchesText,
        string overrideText,
        string expectedPrefix)
    {
        var mutatedBatchesPath = Path.Combine(tempRoot, Guid.NewGuid() + "-batches.tsv");
        var mutatedOverridePath = Path.Combine(tempRoot, Guid.NewGuid() + "-leaf-mode-overrides.tsv");

        // The override is the same kind of live input as batches.tsv: a bad mode must
        // fail before the runtime, otherwise an old pack result can be confused with
        // a per-method proof.
        WriteText(mutatedBatchesPath, batchesText);
        WriteText(mutatedOverridePath, overrideText);
        var report = TestSuiteBatchManifest.ValidateRepository(
            repoRoot,
            mutatedBatchesPath,
            leafModeOverridesPath: mutatedOverridePath);

        Assert.Contains(report.Problems, problem => problem.StartsWith(expectedPrefix, StringComparison.Ordinal));
    }

    private static void AssertServerOwnedReplayManifestAttestationBatchProblem(
        string repoRoot,
        TestSuiteBatchRepositoryInventory inventory,
        string tempRoot,
        string batchesText,
        string expectedPrefix)
    {
        var mutatedBatchesPath = Path.Combine(tempRoot, Guid.NewGuid() + "-batches.tsv");

        // The mutations of the replay/passport batch live in a temporary TSV: the live row
        // stays a good contract, while a bad route must fail before the runtime.
        WriteText(mutatedBatchesPath, batchesText);
        var report = TestSuiteBatchManifest.ValidateRepository(repoRoot, inventory, mutatedBatchesPath);

        Assert.Contains(report.Problems, problem => problem.StartsWith(expectedPrefix, StringComparison.Ordinal));
    }

    private static void AssertPhase08CommonUserTwoLegLifecycleBatchProblem(
        string repoRoot,
        TestSuiteBatchRepositoryInventory inventory,
        string tempRoot,
        string batchesText,
        string expectedPrefix)
    {
        var mutatedBatchesPath = Path.Combine(tempRoot, Guid.NewGuid() + "-batches.tsv");

        // The mutations of Phase 08 live in a temporary TSV: the checked-in route
        // stays a good contract, while a bad one proves the sensitivity.
        WriteText(mutatedBatchesPath, batchesText);
        var report = TestSuiteBatchManifest.ValidateRepository(repoRoot, inventory, mutatedBatchesPath);

        Assert.Contains(report.Problems, problem => problem.StartsWith(expectedPrefix, StringComparison.Ordinal));
    }

    private static void AssertSingletonFlowNodeIdentityBatchProblem(
        string repoRoot,
        TestSuiteBatchRepositoryInventory inventory,
        string tempRoot,
        string batchesText,
        string expectedPrefix)
    {
        var mutatedBatchesPath = Path.Combine(tempRoot, Guid.NewGuid() + "-batches.tsv");

        // The mutations of the singleton group live separately from the canonical TSV: the live
        // ladder stays good, while each bad variant must give its own
        // explicit refusal before the runtime is launched. The check of the prefix binds the refusal
        // to the needed guard condition, so that the problem is not lost as general noise.
        WriteText(mutatedBatchesPath, batchesText);
        var report = TestSuiteBatchManifest.ValidateRepository(repoRoot, inventory, mutatedBatchesPath);

        Assert.Contains(report.Problems, problem => problem.StartsWith(expectedPrefix, StringComparison.Ordinal));
    }

    private static void AssertLogicalTopologyAndResultGapBatchProblem(
        string repoRoot,
        TestSuiteBatchRepositoryInventory inventory,
        string tempRoot,
        string batchesText,
        string expectedPrefix)
    {
        var mutatedBatchesPath = Path.Combine(tempRoot, Guid.NewGuid() + "-batches.tsv");

        // Each corruption of the new group receives a temporary TSV of its own: the common inventory
        // of classes can be cached, but the changing list of groups must be checked
        // anew, so that a renaming, a deletion, an extra class, a wrong DLL and
        // a deletion of the row do not mask each other.
        WriteText(mutatedBatchesPath, batchesText);
        var report = TestSuiteBatchManifest.ValidateRepository(repoRoot, inventory, mutatedBatchesPath);

        Assert.Contains(report.Problems, problem => problem.StartsWith(expectedPrefix, StringComparison.Ordinal));
    }

    private static void AssertResultGapTrainingPairWriterBatchProblem(
        string repoRoot,
        TestSuiteBatchRepositoryInventory inventory,
        string tempRoot,
        string batchesText,
        string expectedPrefix)
    {
        var mutatedBatchesPath = Path.Combine(tempRoot, Guid.NewGuid() + "-batches.tsv");

        // Each corruption of the pair-writing group receives a temporary TSV of its own: the inventory of classes
        // can be reused, but the result of checking a changed ladder
        // must not be cached between scenarios.
        WriteText(mutatedBatchesPath, batchesText);
        var report = TestSuiteBatchManifest.ValidateRepository(repoRoot, inventory, mutatedBatchesPath);

        Assert.Contains(report.Problems, problem => problem.StartsWith(expectedPrefix, StringComparison.Ordinal));
    }

    private static void AssertSingleCombinationGraphRunnerBatchProblem(
        string repoRoot,
        TestSuiteBatchRepositoryInventory inventory,
        string tempRoot,
        string batchesText,
        string expectedPrefix)
    {
        var mutatedBatchesPath = Path.Combine(tempRoot, Guid.NewGuid() + "-batches.tsv");

        // Each mutation of the graph execution row is checked separately: this way
        // a renaming, a loss of the class, an extra term, a wrong DLL and a return to
        // the remainder do not mask each other.
        WriteText(mutatedBatchesPath, batchesText);
        var report = TestSuiteBatchManifest.ValidateRepository(repoRoot, inventory, mutatedBatchesPath);

        Assert.Contains(report.Problems, problem => problem.StartsWith(expectedPrefix, StringComparison.Ordinal));
    }

    private static void AssertPairGraphBatchPriority(
        TestSuiteBatchGuardReport report,
        TestSuiteBatchRow exactRow,
        string expectedOrder)
    {
        Assert.Equal(expectedOrder, exactRow.Order);
        foreach (var broadBatchId in PairGraphBroadCollisionBatchIds())
        {
            var broadRow = Assert.Single(report.Rows, row => row.BatchId == broadBatchId);
            Assert.True(
                exactRow.LineNumber < broadRow.LineNumber,
                $"{exactRow.BatchId} должен стоять до {broadBatchId}: точная строка {exactRow.LineNumber}, широкая строка {broadRow.LineNumber}");
        }
    }

    private static string MoveBatchLineAfterBatch(string text, string movingBatchId, string anchorBatchId)
    {
        var normalized = text.Replace("\r\n", "\n", StringComparison.Ordinal);
        var keepTrailingNewLine = normalized.EndsWith('\n');
        var body = keepTrailingNewLine ? normalized.TrimEnd('\n') : normalized;
        var lines = body.Split('\n').ToList();
        var movingIndex = FindBatchLineIndex(lines, movingBatchId);
        var movingLine = lines[movingIndex];
        lines.RemoveAt(movingIndex);
        var anchorIndex = FindBatchLineIndex(lines, anchorBatchId);

        // We move only the row in a temporary copy of the TSV: we leave the numbers as
        // they are, because we check precisely the order of the first match in the file.
        lines.Insert(anchorIndex + 1, movingLine);
        return string.Join('\n', lines) + (keepTrailingNewLine ? "\n" : string.Empty);
    }

    private static int FindBatchLineIndex(IReadOnlyList<string> lines, string batchId)
    {
        for (var index = 0; index < lines.Count; index++)
        {
            var parts = lines[index].Split('\t');
            if (parts.Length > 1 && string.Equals(parts[1], batchId, StringComparison.Ordinal))
                return index;
        }

        throw new InvalidOperationException("Batch line was not found: " + batchId);
    }

    private static void AssertModelActivationBatchProblem(
        string repoRoot,
        TestSuiteBatchRepositoryInventory inventory,
        string tempRoot,
        string batchesText,
        string expectedPrefix)
    {
        var mutatedBatchesPath = Path.Combine(tempRoot, Guid.NewGuid() + "-batches.tsv");

        // The mutations of the model activation inventory live in a temporary TSV: the current
        // canonical file stays the reference, while a bad route must fail.
        WriteText(mutatedBatchesPath, batchesText);
        var report = TestSuiteBatchManifest.ValidateRepository(repoRoot, inventory, mutatedBatchesPath);

        Assert.Contains(report.Problems, problem => problem.StartsWith(expectedPrefix, StringComparison.Ordinal));
    }

    private static void AssertLogicalLadderMetadataProblem(
        string repoRoot,
        TestSuiteBatchRepositoryInventory inventory,
        string tempRoot,
        string batchesText,
        string expectedPrefix)
    {
        var mutatedBatchesPath = Path.Combine(tempRoot, Guid.NewGuid() + "-logical-ladder-batches.tsv");

        // The mutations of the logical layout go through the same live validator
        // as the canonical `batches.tsv`: the test changes only a temporary copy
        // and requires a hard error of the check, without relying on the human
        // comment in the file.
        WriteText(mutatedBatchesPath, batchesText);
        var report = TestSuiteBatchManifest.ValidateRepository(repoRoot, inventory, mutatedBatchesPath);

        Assert.Contains(report.Problems, problem => problem.StartsWith(expectedPrefix, StringComparison.Ordinal));
    }

    private static void AssertBatchAssignment(
        TestSuiteBatchGuardReport report,
        string dll,
        string classFqn,
        string expectedBatchId)
    {
        var assignment = Assert.Single(
            report.Assignments,
            candidate =>
                string.Equals(candidate.TestClass.Dll, dll, StringComparison.Ordinal) &&
                string.Equals(candidate.TestClass.FullyQualifiedName, classFqn, StringComparison.Ordinal));

        Assert.Equal(expectedBatchId, assignment.BatchId);
    }

    private static void AssertRetainedDomainModelRegistryBatchProblem(
        string repoRoot,
        TestSuiteBatchRepositoryInventory inventory,
        string tempRoot,
        string batchesText,
        string expectedPrefix)
    {
        var mutatedBatchesPath = Path.Combine(tempRoot, Guid.NewGuid() + "-batches.tsv");

        // Each mutation of the protected catalogue receives a temporary TSV of its own:
        // this way a renaming, a loss of the class, an extra term, a wrong DLL and
        // a return to the remainder are checked independently.
        WriteText(mutatedBatchesPath, batchesText);
        var report = TestSuiteBatchManifest.ValidateRepository(repoRoot, inventory, mutatedBatchesPath);

        Assert.Contains(report.Problems, problem => problem.StartsWith(expectedPrefix, StringComparison.Ordinal));
    }

    private static void AssertActiveWeakSnapshotEmpty(string repoRoot)
    {
        // Once the last old runtime class has received an exact human
        // route, the active list of weak classes must become empty.
        Assert.Empty(TestSuiteBatchManifest.ReadLegacySnapshot(
            Path.Combine(repoRoot, "Tests", "TestSuiteBatchLegacySnapshot.txt")).Rows);
    }

    private static ActualRepositoryInventoryContext BuildActualRepositoryInventory()
    {
        var repoRoot = TestSuiteBatchManifest.FindRepositoryRoot();

        // The live repo inventory is expensive: the helper brings up all the test csproj files and
        // builds a Roslyn compilation over the sources. We cache only
        // the immutable projects/classes; each mutation receives a temporary
        // TSV of its own and goes through the manifest validation anew, so the scenarios do not share
        // mutable state and do not pollute each other.
        var inventory = TestSuiteBatchManifest.CreateRepositoryInventory(repoRoot);

        return new ActualRepositoryInventoryContext(repoRoot, inventory);
    }

    private static string[] OrchestrationRoutingProductBoundaryClassFqns()
        =>
        [
            "LlmFromScratch.Tests.MultiSubPhaseRouterLearnedAuthorityTests",
            "LlmFromScratch.Tests.OrchestratorModelTests",
            "LlmFromScratch.Tests.PluginBoundaryTests",
            "LlmFromScratch.Tests.PromptRoutingInputCompilerUnitTests",
            "LlmFromScratch.Tests.ReflectionWiringTests",
            "LlmFromScratch.Tests.SolutionProductProjectRegistrationTests",
            "ThinClientApiContractTests"
        ];

    private static string[] DesignConversionLiveLocalServerMethodDiagnosticClassFqns()
        =>
        [
            "DesignConversionLiveLocalServerTests"
        ];

    private static string DesignConversionLiveLocalServerMethodDiagnosticClassBoundaryFilter()
        => string.Join('|', DesignConversionLiveLocalServerMethodDiagnosticClassFqns().Select(classFqn => "FullyQualifiedName~" + classFqn + "."));

    private static string[] TestInfrastructureEvidenceMeasurementClassFqns()
        =>
        [
            "LlmFromScratch.Tests.CrossStackFlowSeedHonestyTests",
            "LlmFromScratch.Tests.MeasurementNoisePolicyTests",
            "LlmFromScratch.Tests.TestOwnedOutputRootTests",
            "LlmFromScratch.Tests.TestSuiteBatchInventoryGuardTests",
            "LlmFromScratch.Tests.WorkLeftRagEvidenceIndexTests"
        ];

    private static string[] ServerOwnedReplayManifestAttestationClassFqns()
        =>
        [
            "LlmFromScratch.Tests.ServerOwnedLogicalCapabilityReplayVerificationCompositionTests"
        ];

    private static string ServerOwnedReplayManifestAttestationClassBoundaryFilter()
        => string.Join('|', ServerOwnedReplayManifestAttestationClassFqns().Select(classFqn => "FullyQualifiedName~" + classFqn + "."));

    private static string[] Phase08CommonUserTwoLegLifecycleClassFqns()
        =>
        [
            "LlmFromScratch.Tests.Phase08CommonUserTwoLegLifecycleTests"
        ];

    private static string Phase08CommonUserTwoLegLifecycleClassBoundaryFilter()
        => string.Join('|', Phase08CommonUserTwoLegLifecycleClassFqns().Select(classFqn => "FullyQualifiedName~" + classFqn + "."));

    // The list deliberately consists of one class: the neighbouring tests from the same file
    // must stay in their own routes or in the remainder until a separate decision.
    private static string[] SingletonFlowNodeIdentityClassFqns()
        =>
        [
            "LlmFromScratch.Tests.SingletonIdentityTests"
        ];

    // The filter is assembled with a dot after the class name: VSTest sees methods as
    // Class.Method, and the similar SingletonIdentityTestsLookalike does not match.
    private static string SingletonFlowNodeIdentityClassBoundaryFilter()
        => string.Join('|', SingletonFlowNodeIdentityClassFqns().Select(classFqn => "FullyQualifiedName~" + classFqn + "."));

    // The two classes are listed in the same order as the resulting array after
    // sorting: this way the check compares the composition and not an accidental order.
    private static string[] LogicalTopologyAndResultGapClassFqns()
        =>
        [
            "LlmFromScratch.Tests.TopologyMutationFlowTests",
            "ResultGapLogicalHierarchyTests"
        ];

    private static string LogicalTopologyAndResultGapClassBoundaryFilter()
        => string.Join('|', LogicalTopologyAndResultGapClassFqns().Select(classFqn => "FullyQualifiedName~" + classFqn + "."));

    private static string[] ResultGapTrainingPairWriterClassFqns()
        =>
        [
            "ResultGapPhase07DpoWriterTests"
        ];

    private static string ResultGapTrainingPairWriterClassBoundaryFilter()
        => string.Join('|', ResultGapTrainingPairWriterClassFqns().Select(classFqn => "FullyQualifiedName~" + classFqn + "."));

    private static string[] SingleCombinationGraphRunnerClassFqns()
        =>
        [
            "SingleCombinationGraphCandidateRunnerTests"
        ];

    private static string SingleCombinationGraphRunnerClassBoundaryFilter()
        => string.Join('|', SingleCombinationGraphRunnerClassFqns().Select(classFqn => "FullyQualifiedName~" + classFqn + "."));

    private static string[] RetainedDomainModelRegistryClassFqns()
        =>
        [
            "RetainedDomainModelRegistryTests"
        ];

    private static string RetainedDomainModelRegistryClassBoundaryFilter()
        => string.Join('|', RetainedDomainModelRegistryClassFqns().Select(classFqn => "FullyQualifiedName~" + classFqn + "."));

    private static string[] PairGraphBroadCollisionBatchIds()
        =>
        [
            "dynamic-graph",
            "teaching-translation-dpo",
            "orchestration-skills-wiki"
        ];

    private static string[] ModelActivationClassFqns()
        =>
        [
            "DesignConversionActivatedModelRepositoryHostRuntimeTests",
            "DesignConversionExternalVisualAiReceiptTrustTests",
            "DesignConversionHumanApprovalTests",
            "DesignConversionImprovementLoopSemanticsTests",
            "DesignConversionModelActivationRegistryTests",
            "DesignConversionModelActivationRouteRuntimeTests"
        ];

    private static string ModelActivationClassBoundaryFilter()
        => string.Join('|', ModelActivationClassFqns().Select(classFqn => "FullyQualifiedName~" + classFqn + "."));

    private static WeakSnapshotFixture CreateWeakSnapshotFixture(
        string repoRoot,
        string source,
        params string[] rows)
    {
        CreateTestProject(repoRoot, "Tests", "Synthetic.Tests", source);
        var batchesPath = Path.Combine(repoRoot, "tools", "test-batches", "batches.tsv");
        var activeSnapshotPath = Path.Combine(repoRoot, "Tests", "TestSuiteBatchLegacySnapshot.txt");
        var weakBaselinePath = Path.Combine(repoRoot, "Tests", "TestSuiteBatchLegacyWeakBaseline.txt");
        WriteText(batchesPath, Manifest(rows));
        var report = TestSuiteBatchManifest.ValidateRepository(
            repoRoot,
            batchesPath,
            snapshotPath: null,
            options: TestSuiteBatchGuardOptions.Synthetic);

        return new WeakSnapshotFixture(batchesPath, activeSnapshotPath, weakBaselinePath, report);
    }

    private static TestSuiteBatchGuardReport ValidateWeakFixture(
        WeakSnapshotFixture fixture,
        string? requiredLegacyWeakBaselineBodySha256 = null)
        => TestSuiteBatchManifest.ValidateRepository(
            Path.GetFullPath(Path.Combine(Path.GetDirectoryName(fixture.BatchesPath)!, "..", "..")),
            fixture.BatchesPath,
            fixture.ActiveSnapshotPath,
            options: TestSuiteBatchGuardOptions.Synthetic with
            {
                RequireSnapshot = true,
                RequireWeakBaseline = true,
                RequiredLegacyWeakBaselineBodySha256 = requiredLegacyWeakBaselineBodySha256
            },
            legacyWeakBaselinePath: fixture.WeakBaselinePath);

    private static string Manifest(params string[] rows)
        => TestSuiteBatchManifest.BatchHeader + "\n" + string.Concat(rows);

    private static string Row(string order, string batchId, string dll, string filter)
        => $"{order}\t{batchId}\tSynthetic human name\t{dll}\t{filter}\t1\ttrue\tany\tSynthetic platform reason.\n";

    private static string ClassSource(string classFqn)
    {
        var lastDot = classFqn.LastIndexOf('.');
        var namespaceName = lastDot < 0 ? string.Empty : classFqn[..lastDot];
        var className = lastDot < 0 ? classFqn : classFqn[(lastDot + 1)..];
        var namespaceLine = string.IsNullOrWhiteSpace(namespaceName)
            ? string.Empty
            : $"namespace {namespaceName};\n";

        return namespaceLine +
            $"public sealed class {className}\n" +
            "{\n" +
            "    [Fact]\n" +
            "    public void Works()\n" +
            "    {\n" +
            "        Assert.True(true);\n" +
            "    }\n" +
            "}\n";
    }

    private static void AssertNoProblems(TestSuiteBatchGuardReport report)
        => Assert.True(
            report.Problems.Count == 0,
            "Guard problems:\n" + string.Join('\n', report.Problems));

    private static string SnapshotHeaderValue(string snapshotText, string key)
    {
        var prefix = key + "\t";
        foreach (var line in snapshotText.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n'))
        {
            if (line.StartsWith(prefix, StringComparison.Ordinal))
                return line[prefix.Length..];
        }

        throw new InvalidOperationException("Snapshot header key was not found: " + key);
    }

    private static void CreateTestProject(
        string repoRoot,
        string relativeDirectory,
        string assemblyName,
        string? source,
        IReadOnlyList<string>? linkedSources = null)
    {
        var projectDirectory = Path.Combine(repoRoot, relativeDirectory);
        Directory.CreateDirectory(projectDirectory);
        if (source is not null)
            WriteText(Path.Combine(projectDirectory, assemblyName.Replace('.', '_') + ".cs"), source);

        var linkedCompileItems = string.Concat((linkedSources ?? Array.Empty<string>())
            .Select(path => $"    <Compile Include=\"{path}\" Link=\"{Path.GetFileName(path)}\" />\n"));
        var projectText =
            "<Project Sdk=\"Microsoft.NET.Sdk\">\n" +
            "  <PropertyGroup>\n" +
            "    <TargetFramework>net9.0</TargetFramework>\n" +
            $"    <AssemblyName>{assemblyName}</AssemblyName>\n" +
            "  </PropertyGroup>\n" +
            "  <ItemGroup>\n" +
            "    <PackageReference Include=\"Microsoft.NET.Test.Sdk\" Version=\"17.12.0\" />\n" +
            "    <PackageReference Include=\"xunit\" Version=\"2.9.2\" />\n" +
            "  </ItemGroup>\n" +
            (linkedCompileItems.Length == 0
                ? string.Empty
                : "  <ItemGroup>\n" + linkedCompileItems + "  </ItemGroup>\n") +
            "</Project>\n";

        WriteText(Path.Combine(projectDirectory, assemblyName + ".csproj"), projectText);
    }

    private static void WriteText(string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text, Utf8NoBom);
    }

    private sealed record WeakSnapshotFixture(
        string BatchesPath,
        string ActiveSnapshotPath,
        string WeakBaselinePath,
        TestSuiteBatchGuardReport Report);

    private sealed record ActualRepositoryInventoryContext(
        string RepoRoot,
        TestSuiteBatchRepositoryInventory Inventory);
}
