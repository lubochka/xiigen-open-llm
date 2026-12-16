// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Acceptance of the transfer of the report reader: a training report does not turn
// an unmeasured value into zero.
//
// What was wrong. The report `LogicalDpoTrainingResult` declared the loss and the accuracy
// of the last step as mandatory numbers (`float`), and the place where the report is built
// converted the absence of a step receipt into zero (`lastMetrics?.Loss ?? 0f`). A zero
// in the field of a measured value reads as a measured fact. For the loss it lies in the
// FLATTERING direction, since a zero loss is the best possible outcome of training; for the
// accuracy in the OPPOSITE one, since a zero accuracy reads as a complete failure. That is why
// both values are kept apart from zero together, by one decision: this is one work, not two.
//
// Why this acceptance consists of two different assertions, not one.
// The contract and the place of building protect different things, and neither of the two covers
// the other:
//   (1) the contract assertion checks that absence is EXPRESSIBLE: the fields
//       are declared optional, and absence reaches the reader
//       as absence. On the former contract this assertion fails, because
//       `float` can never be empty;
//   (2) the structural assertion checks that absence is NOT CONVERTED into
//       a number at the very place of building. It is needed because the measured fact
//       is this: the expression `lastMetrics?.Loss ?? 0f` with an optional
//       `float?` field compiles quite legitimately. That is, the optional contract
//       by itself does NOT forbid reintroducing the conversion, and
//       the contract assertion is not enough for acceptance.
//
// Why the acceptance is not behavioural along the production path, and this is measured, not
// assumed. The absence of a receipt on the path of building the report is today
// UNREACHABLE: the step count is checked against a range from one to five
// (`LogicalDpoTrainingUnit.ValidateMaxStepCount`) before entering the loop, the only
// call site passes exactly the checked value, the loop goes from the first step
// to the count inclusive and therefore makes at least one step, and the body of the step either
// assigns the receipt or returns a refusal and does not get as far as building
// the report. So a training run in which both values are absent cannot be reproduced
// through the production path, and a check that tried to do so
// would check an unreachable state. The repair does not lose its sense because of this:
// what is removed is not a number observed today but a lie that would be inherited by
// the first future reader, the one who permits a zero step budget or puts together
// a report from partially read receipts.
//
// What this acceptance does NOT prove. It does not start training and does not measure
// quality. It does not assert that any number reported today
// changed: with an existing receipt the report carries the same value as
// before. Exactly one thing is asserted: the absence of a measurement is no longer given out as
// a measured zero.

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Reflection;
using AgentInfrastructure.Logical;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

public sealed class DpoTrainingReportKeepsAbsentMeasurementAbsentTests
{
    // The production place where the training report is built.
    private const string ReportBuilder =
        "18.CapabilityTraining/LlmIngredientLogicalUnits.cs";

    [Theory]
    [InlineData("LastLoss")]
    [InlineData("LastAccuracy")]
    public void ReportFieldCanExpressAnUnmeasuredValue(string fieldName)
    {
        // The actual type of the product assembly is taken, not a copy in the test.
        var property = typeof(LogicalDpoTrainingResult).GetProperty(
            fieldName,
            BindingFlags.Public | BindingFlags.Instance);
        Assert.NotNull(property);

        // The field must be an optional single-precision number. On the former
        // contract `float` stood here, which has no "not measured" state
        // at all, so this assertion fails on the former code.
        Assert.Equal(typeof(float?), property!.PropertyType);
    }

    [Fact]
    public void AbsentMeasurementStaysAbsentInsteadOfBecomingZero()
    {
        // A report in which both values are not measured. On the former contract such
        // a report could not even be built: the mandatory number required
        // substituting zero, and exactly this substitution was the defect.
        var report = new LogicalDpoTrainingResult(
            PreferenceCount: 1,
            DpoStepCount: 1,
            LoraAdapterCount: 1,
            LastLoss: null,
            LastAccuracy: null,
            TrainingTimeMs: 1,
            MetricFilePaths: [],
            IngredientIds: ["11.DPO:DpoTrainer"]);

        // Absence reaches the reader as absence.
        Assert.Null(report.LastLoss);
        Assert.Null(report.LastAccuracy);

        // And this is not the same as a measured zero: a report with a real zero
        // is distinguishable from a report without a measurement. If absence were converted into
        // zero, these two reports would become indistinguishable: exactly the loss of
        // distinguishability that the transfer removes.
        var measuredZero = report with { LastLoss = 0f, LastAccuracy = 0f };
        Assert.NotNull(measuredZero.LastLoss);
        Assert.NotNull(measuredZero.LastAccuracy);
        Assert.NotEqual(report, measuredZero);
    }

    [Theory]
    [InlineData("LastLoss")]
    [InlineData("LastAccuracy")]
    public void ReportBuilderReadsTheReceiptWithoutCoercingAbsenceToANumber(
        string fieldName)
    {
        // The argument of the report is taken from the actual text of the production file.
        var argument = ReportArgumentFor(fieldName);

        // The argument must be a conditional read of the receipt and nothing more:
        // `<receipt>?.<field>`. Any coalescing with a number here is the former
        // defect, and it must fail, although with an optional field
        // it would compile legitimately.
        var access = Assert.IsType<ConditionalAccessExpressionSyntax>(argument);
        var binding = Assert.IsType<MemberBindingExpressionSyntax>(
            access.WhenNotNull);
        Assert.Equal(fieldName.Replace("Last", ""), binding.Name.Identifier.ValueText);

        // Not a single null-coalescing inside this argument.
        Assert.Empty(argument
            .DescendantNodesAndSelf()
            .OfType<BinaryExpressionSyntax>()
            .Where(node => node.IsKind(SyntaxKind.CoalesceExpression)));
    }

    [Fact]
    public void NoProductionReportConstructionCoercesTheseFieldsToANumber()
    {
        // The list of building places is collected by the name of the created type, not by
        // the name of the enclosing method: otherwise a place with a different name would drop out.
        var root = FindRepositoryRoot();
        var offenders = new List<string>();
        var inspected = 0;
        foreach (var path in Directory
            .EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
            .Where(path => !IsOutsideProductionScope(root, path)))
        {
            var source = File.ReadAllText(path);
            if (!source.Contains("new LogicalDpoTrainingResult(", StringComparison.Ordinal))
                continue;

            var tree = CSharpSyntaxTree.ParseText(source);
            foreach (var creation in tree.GetRoot()
                .DescendantNodes()
                .OfType<ObjectCreationExpressionSyntax>()
                .Where(IsReportCreation))
            {
                inspected++;
                // The loss and the accuracy of the last step are taken by the same parse
                // as above: by name if the argument is named, otherwise by its place
                // in the declaration, with a check that the place is not taken by another name.
                // Coalescing with a number in either of them brings back the former defect.
                var arguments = creation.ArgumentList?.Arguments ?? default;
                foreach (var fieldName in new[] { "LastLoss", "LastAccuracy" })
                {
                    var argument = ArgumentFor(arguments, fieldName);
                    if (argument is null)
                        continue;

                    var coercions = argument
                        .DescendantNodesAndSelf()
                        .OfType<BinaryExpressionSyntax>()
                        .Where(node => node.IsKind(SyntaxKind.CoalesceExpression));
                    if (coercions.Any())
                    {
                        offenders.Add(
                            Path.GetRelativePath(root, path).Replace('\\', '/') +
                            ":" +
                            (argument.GetLocation()
                                .GetLineSpan().StartLinePosition.Line + 1) +
                            " (" + fieldName + ")");
                    }
                }
            }
        }

        // If the building place has disappeared entirely, staying silent is forbidden: the check must
        // fail loudly, not quietly become meaningless.
        Assert.True(
            inspected > 0,
            "No production construction of the DPO training report was found.");
        Assert.Empty(offenders);
    }

    // The argument of the report standing in the place of the named field, from the actual text.
    private static ExpressionSyntax ReportArgumentFor(string fieldName)
    {
        var full = Path.Combine(
            FindRepositoryRoot(),
            ReportBuilder.Replace('/', Path.DirectorySeparatorChar));
        var tree = CSharpSyntaxTree.ParseText(File.ReadAllText(full));
        Assert.Empty(tree.GetDiagnostics()
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error));

        // Exactly one place of building the report per file: the appearance of a second one will fail
        // the check here instead of making it quietly check the wrong one.
        var creation = Assert.Single(tree.GetRoot()
            .DescendantNodes()
            .OfType<ObjectCreationExpressionSyntax>()
            .Where(IsReportCreation));

        var argument = ArgumentFor(creation.ArgumentList!.Arguments, fieldName);
        Assert.NotNull(argument);
        return argument!;
    }

    // The argument that corresponds to the named field of the record. First by NAME, if
    // the argument is named: then a reordering of the arguments will not deceive the check. If
    // there is no name, by the place in the record's declaration, but with an explicit comparison that this place
    // is not taken by another name; otherwise the positional parse would read the wrong field and
    // the check would pass on the wrong argument, that is, would silently check the wrong
    // thing. This is exactly the class of error that has already occurred in this work:
    // the idiom is legitimate, the parse is silent, the answer is wrong.
    private static ExpressionSyntax? ArgumentFor(
        SeparatedSyntaxList<ArgumentSyntax> arguments,
        string fieldName)
    {
        foreach (var argument in arguments)
        {
            if (argument.NameColon?.Name.Identifier.ValueText == fieldName)
                return argument.Expression;
        }

        // The declaration order of the record: the pair count, the step count, the adapter count,
        // then the loss and the accuracy of the last step.
        var index = fieldName switch
        {
            "LastLoss" => 3,
            "LastAccuracy" => 4,
            _ => throw new ArgumentOutOfRangeException(nameof(fieldName))
        };
        if (arguments.Count <= index)
            return null;

        var occupant = arguments[index].NameColon?.Name.Identifier.ValueText;
        Assert.True(
            occupant is null || occupant == fieldName,
            $"Argument {index} is named '{occupant}', not '{fieldName}'.");
        return arguments[index].Expression;
    }

    // The building of the report is recognised by the name of the created type.
    private static bool IsReportCreation(ObjectCreationExpressionSyntax creation)
        => creation.Type is IdentifierNameSyntax name &&
           name.Identifier.ValueText == "LogicalDpoTrainingResult";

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
            "DPO_TRAINING_REPORT_TESTS_REPOSITORY_ROOT_NOT_FOUND");
    }
}
