// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Acceptance of the second half of the candidate of the eighty-ninth experiment: which field
// of the receipt the REAL training loop feeds to the stop guard.
//
// Why exactly this kind of check. The guard compares a value with a fixed
// threshold. The ordinary loss field in the vector path is multiplied by the density
// of the training vector on the exact pair branch, while the rewards, the margin and the share of correct ones are not.
// That is why the threshold depended on a property of the data, not on the progress of training.
//
// Why this check could not be behavioural. Both existing files
// of stop reachability tests, `CapabilityTrainingDpoConvergenceReachabilityTests`
// and `DesignConversionDpoConvergenceReachabilityTests`, model the loop THEMSELVES with
// their own flat loss parameter and call the guard directly; they do not go through the receipt
// at all. So which field the real loop passes is not observed by any
// existing test: they check the behaviour of the guard on a substituted
// number, not the choice of the field at the call site. This check closes exactly the choice
// of the field, by reading the actual text of both production loops.
//
// Why it would not have passed on the former code. On the former code the guard's argument
// was the loss field itself, while the field of the unscaled loss did not exist
// at all. So every assertion below fails on the former code.
//
// The area of the assertions is chosen by measured truth, not by convenience. The text
// assertions are limited to the OBSERVATION BRANCH, the conditional statement inside
// which the guard call stands, and not to the enclosing method. The reason is measured: in
// the capability training consumer the enclosing method also contains the reporting
// reader `lastMetrics?.Loss ?? 0f`, which this work order deliberately did not touch.
// A ban on reading the ordinary field in the scope of the method would give a false failure.
//
// What this check does NOT prove. It does not start training and does not measure
// quality: it is the acceptance of the choice of a field at the call site. The numeric difference between the old
// and the new behaviour is measured separately by a verbatim transfer of both loops
// (`Tests/ExperimentFixes/oracle-dpo-guard-reads-unscaled-loss.ps1`): on a
// discriminating set of receipts the stop decision flips in both
// directions, 5 steps against 3 and 3 against 5.
//
// THE BOUNDARY OF THE FULL SWEEP, NAMED DIRECTLY. The assertion
// `NoProductionCallSiteFeedsTheGuardAnyReceiptFieldNamedLoss` looks among
// the call arguments for an access to a member with the name of the ordinary loss field. It
// catches the DIRECT feeding of the field and does not catch feeding through an intermediate
// variable: if a future consumer writes `var x = metrics.Loss;` and
// feeds `x` to the guard, the sweep will stay silent. This is the same class of error that this
// work order met three times in one day: the idiom is legitimate, the parse is silent, the answer is wrong.
// The sweep is deliberately NOT rewritten for chains of assignments: tracing an
// arbitrary chain without a semantic model is impossible, and an attempt to do it
// from the text gives false failures, which are worse than a missing check. For the two
// known consumers the hole is closed by the structural assertion
// `GuardArgumentIsTheCheckedValueOfTheUnscaledField`, which reads where
// the local variable got its value from. For a NEW consumer the acceptance
// is precisely this structural assertion, and it has to be
// extended to that consumer by adding its path to the list at the top of the file. The full
// sweep itself will not catch such a substitution.

namespace LlmFromScratch.Tests.ExperimentFixes;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

public sealed class DpoConvergenceGuardReadsUnscaledLossTests
{
    // Both production consumers of one stop mechanism.
    private const string CapabilityTrainingGuard =
        "18.CapabilityTraining/LlmIngredientLogicalUnits.cs";
    private const string DesignConversionGuard =
        "44.DesignConversionDomain/DesignConversionDpoPolicyCheckpointBridge.cs";

    [Theory]
    [InlineData(CapabilityTrainingGuard)]
    [InlineData(DesignConversionGuard)]
    public void RealTrainingLoopFeedsTheGuardTheUnscaledLoss(string relativePath)
    {
        // The actual text of the production file is taken, not a copy in the test.
        var branch = ObservationBranch(relativePath);
        var text = branch.ToFullString();

        // 1. The value fed to the guard is read from the field of the unscaled
        //    loss. On the former code this field did not exist at all.
        Assert.Contains("UnscaledLoss", text, StringComparison.Ordinal);

        // 2. In the observation branch the ordinary loss field is no longer read. This
        //    is the ban on the former behaviour: on the former code the guard's argument
        //    was precisely that field.
        Assert.DoesNotContain(".Loss)", text, StringComparison.Ordinal);
        Assert.DoesNotContain(".Loss;", text, StringComparison.Ordinal);

        // 3. An empty value is kept apart from zero: there is a "no value" branch, and there is not
        //    a single conversion of absence into a number in this branch.
        Assert.Contains("is null", text, StringComparison.Ordinal);
        Assert.DoesNotContain("?? 0", text, StringComparison.Ordinal);

        // 4. The decision on an empty value is named aloud and is not silent.
        Assert.Contains("TraceWarning", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(CapabilityTrainingGuard)]
    [InlineData(DesignConversionGuard)]
    public void GuardArgumentIsTheCheckedValueOfTheUnscaledField(string relativePath)
    {
        var branch = ObservationBranch(relativePath);

        // The only call of the guard in this branch.
        var invocation = Assert.Single(branch
            .DescendantNodes()
            .OfType<InvocationExpressionSyntax>()
            .Where(IsGuardInvocation));

        // There is exactly one argument: the guard compares one value with the threshold.
        var argument = Assert.Single(invocation.ArgumentList.Arguments).Expression;

        // The argument is the checked value of a local variable, not the receipt
        // field directly: the check for an empty value must stand before the
        // comparison, otherwise the absence of the value would become a number again.
        var access = Assert.IsType<MemberAccessExpressionSyntax>(argument);
        Assert.Equal("Value", access.Name.Identifier.ValueText);
        var localName = Assert.IsType<IdentifierNameSyntax>(access.Expression)
            .Identifier.ValueText;

        // This local variable gets its value precisely from the unscaled
        // loss field of the step receipt.
        var declarator = Assert.Single(branch
            .DescendantNodes()
            .OfType<VariableDeclaratorSyntax>()
            .Where(node => node.Identifier.ValueText == localName));
        var initializer = declarator.Initializer?.Value;
        Assert.NotNull(initializer);
        var initializerAccess = Assert.IsType<MemberAccessExpressionSyntax>(initializer!);
        Assert.Equal("UnscaledLoss", initializerAccess.Name.Identifier.ValueText);
    }

    [Fact]
    public void NoProductionCallSiteFeedsTheGuardAnyReceiptFieldNamedLoss()
    {
        // The list of call sites is collected by the symbol of the called member, not by
        // the name of the enclosing method: otherwise a consumer with a different name would drop out.
        // That is why the list also includes the thin monitor wrapper and the unrelated
        // `ShouldStop` of the orchestrator, and this is right: the assertion below must
        // hold all of them, not only the two known loops.
        var root = FindRepositoryRoot();
        var offenders = new List<string>();
        foreach (var path in Directory
            .EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
            .Where(path => !IsOutsideProductionScope(root, path)))
        {
            var source = File.ReadAllText(path);
            if (!source.Contains(".ShouldStop(", StringComparison.Ordinal))
                continue;

            var tree = CSharpSyntaxTree.ParseText(source);
            foreach (var invocation in tree.GetRoot()
                .DescendantNodes()
                .OfType<InvocationExpressionSyntax>()
                .Where(IsGuardInvocation))
            {
                // It is forbidden to feed the guard the field named `Loss` directly: this is
                // exactly the former behaviour, because of which the fixed threshold
                // depended on the density of the training vector.
                var feedsLossField = invocation.ArgumentList.Arguments
                    .Select(argument => argument.Expression)
                    .OfType<MemberAccessExpressionSyntax>()
                    .Any(access => access.Name.Identifier.ValueText == "Loss");
                if (feedsLossField)
                {
                    offenders.Add(
                        Path.GetRelativePath(root, path).Replace('\\', '/') +
                        ":" +
                        (invocation.GetLocation()
                            .GetLineSpan().StartLinePosition.Line + 1));
                }
            }
        }

        Assert.Empty(offenders);
    }

    // The observation branch: the conditional statement inside which the guard call
    // and the reading of the receipt field stand. The area is deliberately narrower than the method: see
    // the explanation in the file header.
    private static IfStatementSyntax ObservationBranch(string relativePath)
    {
        var full = Path.Combine(
            FindRepositoryRoot(),
            relativePath.Replace('/', Path.DirectorySeparatorChar));
        var tree = CSharpSyntaxTree.ParseText(File.ReadAllText(full));
        Assert.Empty(tree.GetDiagnostics()
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error));

        // Exactly one guard call per file: if there are more of them, the check
        // will fail here instead of quietly checking the wrong one.
        var invocation = Assert.Single(tree.GetRoot()
            .DescendantNodes()
            .OfType<InvocationExpressionSyntax>()
            .Where(IsGuardInvocation));

        // The nearest enclosing conditional statement that also contains
        // the reading of the unscaled field is taken: this is the whole observation branch.
        return Assert.Single(invocation.Ancestors()
            .OfType<IfStatementSyntax>()
            .Where(statement => statement.ToFullString().Contains(
                "UnscaledLoss",
                StringComparison.Ordinal))
            .Take(1));
    }

    // The guard call is recognised by the name of the called member.
    private static bool IsGuardInvocation(InvocationExpressionSyntax invocation)
        => invocation.Expression is MemberAccessExpressionSyntax access &&
           access.Name.Identifier.ValueText == "ShouldStop";

    // The experiment hosts, their isolated copies, the tests and the build directories are not
    // production code of the product.
    private static bool IsOutsideProductionScope(string root, string path)
    {
        var relative = Path.GetRelativePath(root, path).Replace('\\', '/');
        return relative.StartsWith("experiments-v2/", StringComparison.Ordinal) ||
               relative.StartsWith("35.ExperimentsV2/", StringComparison.Ordinal) ||
               relative.StartsWith("Tests/", StringComparison.Ordinal) ||
               relative.StartsWith("TestResults/", StringComparison.Ordinal) ||
               relative.Contains("/bin/", StringComparison.Ordinal) ||
               relative.Contains("/obj/", StringComparison.Ordinal);
    }

    // Climbs from the build folder to the repository root so that the paths do not depend
    // on the launch location. The same technique as in the neighbouring tests of this folder.
    private static string FindRepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "LlmFromScratch.sln")))
                return current.FullName;

            current = current.Parent;
        }

        throw new DirectoryNotFoundException(
            "DPO_CONVERGENCE_GUARD_TESTS_REPOSITORY_ROOT_NOT_FOUND");
    }
}
