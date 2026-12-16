// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Acceptance of the transfer of a candidate measured independently by three experiments: the confidence
// threshold of the trainable neighbour memory is named honestly and is NOT used as
// a refusal.
//
// What was wrong. The flag was called `UseConfidenceFloor`, and the threshold
// `ConfidenceFloor`. Both read as a hard minimum that an answer must
// reach. In fact, below the threshold the unit returns the answer of the nearest neighbour and only
// adds the warning "knowledge edge", and this warning is an INPUT OF THE TRAINING
// LOOP: by it the orchestrator orders a training example and prepares training branches.
//
// The behaviour is NOT changed by this transfer, and this is the main thing. Only the names are changed,
// and so the acceptance has no behavioural distinction by construction. Instead of it
// the acceptance holds an INVARIANT: the signal is not used as a refusal anywhere
// in production code. Such a check fails on the day when somebody turns it into
// a gate, and this is exactly what has to be protected.
//
// Why it must not be made a gate: two measured grounds, separately.
//
// The first, a number. Experiment ninety-three observed four cases below the threshold:
// confidences 0.6761, 0.6, 0.6, 0.6 with a threshold of 0.70. All twelve answers
// of that run were RIGHT, so all four warnings are false, and the precision
// of the signal is zero out of four. A refusal on this signal would have rejected four right
// answers out of the four observed.
//
// The second, a break of the feedback. A refusal would have deprived the training loop of its input:
// the lesson planner (`AdaptiveLogicalOrchestrator`, ordering a training example for
// a branch with this flag) and the selection of training branches would have stopped working exactly
// where training is most needed.
//
// What this acceptance does NOT prove. It does not measure how many answers will change in
// a working product: none of the three experiments measured that. Four cases
// are four cases on one panel, not a frequency. Removing a contract defect
// is not an improvement of quality and is not called that.

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Reflection;
using System.Text.Json;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

public sealed class LowConfidenceLessonSignalContractTests
{
    // The only production place where the flag is read together with the threshold.
    private const string SignalReader =
        "21.AgentInfrastructure/Logical/KnnLogicalUnit.cs";

    // The measuring tool whose recipe field must not be renamed.
    private const string ProbeProgram = "tools/Rp01MechanismProbe/Program.cs";

    // The recorded recipe file with which this field is linked by name.
    private const string RecordedRecipe =
        ".kiro/xiigen-slices/work/results/MICRO-KNN-ORDER-20261016-01/recipe.json";

    [Fact]
    public void HonestNameIsTheRealFlagAndTheOldNameOnlyForwardsToIt()
    {
        var type = typeof(LogicalExecutionFlags);

        // The real name speaks of ordering a lesson, not of a minimum.
        var honest = type.GetProperty(nameof(LogicalExecutionFlags.UseLowConfidenceLessonSignal));
        Assert.NotNull(honest);

        // The former name is kept as an alias and is marked obsolete: twenty
        // frozen experiment hosts take the contract by reference and call it by that name.
#pragma warning disable CS0618
        var legacy = type.GetProperty(nameof(LogicalExecutionFlags.UseConfidenceFloor));
#pragma warning restore CS0618
        Assert.NotNull(legacy);
        Assert.NotNull(legacy!.GetCustomAttribute<ObsoleteAttribute>());

        // The alias has NO storage of its own, so by construction it cannot diverge
        // from the real flag.
        var legacyBackingFields = type
            .GetFields(BindingFlags.Instance | BindingFlags.NonPublic)
            .Where(field => field.Name.Contains("UseConfidenceFloor", StringComparison.Ordinal));
        Assert.Empty(legacyBackingFields);

        // Whichever name is set, one and the same value is read, in both directions.
#pragma warning disable CS0618
        var viaHonest = new LogicalExecutionFlags { UseLowConfidenceLessonSignal = false };
        var viaLegacy = new LogicalExecutionFlags { UseConfidenceFloor = false };
        Assert.False(viaHonest.UseConfidenceFloor);
        Assert.False(viaLegacy.UseLowConfidenceLessonSignal);

        // And the with-expression works through each of the two names.
        var baseline = new LogicalExecutionFlags();
        Assert.False((baseline with { UseLowConfidenceLessonSignal = false }).UseConfidenceFloor);
        Assert.False((baseline with { UseConfidenceFloor = false }).UseLowConfidenceLessonSignal);
#pragma warning restore CS0618
    }

    [Fact]
    public void FlagNameListCarriesTheHonestNameAndNotTheAlias()
    {
        // The alias is not a separate behaviour, so it is not added to the list
        // of names, and the count of names there stayed the same.
        Assert.Contains(
            nameof(LogicalExecutionFlags.UseLowConfidenceLessonSignal),
            LogicalExecutionFlags.OptimizationFlagNames);
        Assert.DoesNotContain(
            "UseConfidenceFloor",
            LogicalExecutionFlags.OptimizationFlagNames);
    }

    [Fact]
    public void SignalIsNeverUsedAsARefusalInProductionCode()
    {
        // This is the main assertion of the transfer. The signal is read in exactly one
        // production place, and there it assembles a WARNING. If somebody
        // turns it into a refusal (returns a refusal, throws an exception or leaves
        // early on this condition), the check will fail.
        var root = FindRepositoryRoot();
        var source = File.ReadAllText(
            Path.Combine(root, SignalReader.Replace('/', Path.DirectorySeparatorChar)));
        var tree = CSharpSyntaxTree.ParseText(source);
        Assert.Empty(tree.GetDiagnostics()
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error));

        // The only reading of the flag in the whole file.
        var read = Assert.Single(tree.GetRoot()
            .DescendantNodes()
            .OfType<MemberAccessExpressionSyntax>()
            .Where(access => access.Name.Identifier.ValueText
                == nameof(LogicalExecutionFlags.UseLowConfidenceLessonSignal)));

        // The nearest enclosing statement in which this reading takes part.
        var statement = read.Ancestors().OfType<StatementSyntax>().First();

        // The reading of the flag must take part in the ASSIGNMENT of the warnings, not
        // in an exit condition: a refusal, an exception or an early return on this
        // condition is exactly the turning of the signal into a gate.
        var declaration = Assert.IsType<LocalDeclarationStatementSyntax>(statement);
        var declarator = Assert.Single(declaration.Declaration.Variables);
        Assert.Equal("warnings", declarator.Identifier.ValueText);

        // And inside the assignment itself there is neither a refusal, nor an exception, nor an exit.
        var assigned = declarator.Initializer?.Value;
        Assert.NotNull(assigned);
        var text = assigned!.ToFullString();
        Assert.DoesNotContain(".Fail(", text, StringComparison.Ordinal);
        Assert.DoesNotContain("throw", text, StringComparison.Ordinal);
        Assert.DoesNotContain("return", text, StringComparison.Ordinal);
    }

    [Fact]
    public void NoProductionFileTurnsTheSignalIntoARefusal()
    {
        // A complete sweep: in all the production code not a single reading of the flag stands
        // in a condition next to which a refusal is returned or an exception
        // is thrown. The sweep is assembled by the NAME OF THE MEMBER THAT IS READ, not by the names
        // of files, so a new consumer with another name will not drop out.
        var root = FindRepositoryRoot();
        var offenders = new List<string>();
        var readSites = 0;
        foreach (var path in Directory
            .EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
            .Where(path => !IsOutsideProductionScope(root, path)))
        {
            var source = File.ReadAllText(path);
            if (!source.Contains(
                    nameof(LogicalExecutionFlags.UseLowConfidenceLessonSignal),
                    StringComparison.Ordinal))
            {
                continue;
            }

            var tree = CSharpSyntaxTree.ParseText(source);
            foreach (var access in tree.GetRoot()
                .DescendantNodes()
                .OfType<MemberAccessExpressionSyntax>()
                .Where(access => access.Name.Identifier.ValueText
                    == nameof(LogicalExecutionFlags.UseLowConfidenceLessonSignal)))
            {
                readSites++;
                var statement = access.Ancestors().OfType<StatementSyntax>().FirstOrDefault();
                if (statement is null)
                    continue;

                // A refusal, an exception or an early exit in the same statement where
                // the flag is read is a gate.
                var statementText = statement.ToFullString();
                var looksLikeRefusal =
                    statementText.Contains(".Fail(", StringComparison.Ordinal) ||
                    statementText.Contains("throw ", StringComparison.Ordinal) ||
                    (statement is IfStatementSyntax branch &&
                     branch.Statement.ToFullString().Contains("return", StringComparison.Ordinal));
                if (looksLikeRefusal)
                {
                    offenders.Add(
                        Path.GetRelativePath(root, path).Replace('\\', '/') +
                        ":" +
                        (access.GetLocation().GetLineSpan().StartLinePosition.Line + 1));
                }
            }
        }

        // If no readings are left at all, the check must fail loudly and not
        // quietly become meaningless.
        Assert.True(readSites > 0, "Не найдено ни одного чтения признака в боевом коде.");
        Assert.Empty(offenders);
    }

    [Fact]
    public void ProbeRecipeFieldNamesStillMatchTheRecordedRecipeKeys()
    {
        // Acceptance of the ban on renaming the recipe fields. These fields are linked
        // with the recorded file by names, and a renaming would disconnect them
        // SILENTLY, with a default value substituted, and comparing the file by its hash
        // would not catch this. The check fails on the day when the names are separated.
        var root = FindRepositoryRoot();
        var recipePath = Path.Combine(
            root,
            RecordedRecipe.Replace('/', Path.DirectorySeparatorChar));
        Assert.True(
            File.Exists(recipePath),
            $"Записанный рецепт не найден: {RecordedRecipe}");

        using var document = JsonDocument.Parse(File.ReadAllBytes(recipePath));
        var recordedKeys = document.RootElement
            .EnumerateObject()
            .Select(property => property.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        // The names of the fields are taken from the actual text of the measuring tool and are not
        // copied here: otherwise the check would agree with itself.
        var probeSource = File.ReadAllText(
            Path.Combine(root, ProbeProgram.Replace('/', Path.DirectorySeparatorChar)));
        var probeTree = CSharpSyntaxTree.ParseText(probeSource);
        var recipeRecord = Assert.Single(probeTree.GetRoot()
            .DescendantNodes()
            .OfType<RecordDeclarationSyntax>()
            .Where(record => record.Identifier.ValueText == "Recipe"));
        var recipeFieldNames = recipeRecord.ParameterList!.Parameters
            .Select(parameter => parameter.Identifier.ValueText)
            .ToArray();

        // Both fields to which the ban applies must go on matching
        // the keys of the recorded file.
        foreach (var guarded in new[] { "ConfidenceFloor", "UseConfidenceFloor" })
        {
            Assert.Contains(guarded, recipeFieldNames);
            Assert.Contains(guarded, recordedKeys);
        }

        // And the ban must be written in words next to them, not kept in memory.
        Assert.Contains(
            "MUST NOT BE RENAMED",
            probeSource,
            StringComparison.Ordinal);
        Assert.Contains(RecordedRecipe, probeSource, StringComparison.Ordinal);
    }

    [Fact]
    public void RouterConfidenceFloorIsADifferentMechanismAndStaysUntouched()
    {
        // The limit of the area. A second, unrelated mechanism bears the same name
        // `ConfidenceFloor` and is SERIALIZED BY NAME in the routing profiles.
        // A sweep by name would have touched it and would have silently broken the saved profiles.
        // This check fixes that the transfer did not touch it.
        var root = FindRepositoryRoot();
        var trainer = File.ReadAllText(Path.Combine(
            root,
            Path.Combine("26.TrainableRouter", "Training", "RoutingProfileTrainer.cs")));
        Assert.Contains("ConfidenceFloor", trainer, StringComparison.Ordinal);
        Assert.DoesNotContain(
            "LessonRequestConfidenceThreshold",
            trainer,
            StringComparison.Ordinal);
    }

    // Experiment hosts, their isolated copies and the build directories are not
    // production code of the product. The tests are excluded deliberately: they have the right to name
    // the flag in their assertions.
    private static bool IsOutsideProductionScope(string root, string path)
    {
        var relative = Path.GetRelativePath(root, path).Replace('\\', '/');
        return relative.StartsWith("experiments-v2/", StringComparison.Ordinal) ||
               relative.StartsWith("35.ExperimentsV2/", StringComparison.Ordinal) ||
               relative.StartsWith("Tests/", StringComparison.Ordinal) ||
               relative.StartsWith("TestResults/", StringComparison.Ordinal) ||
               relative.StartsWith(".kiro/", StringComparison.Ordinal) ||
               relative.StartsWith(".claire/", StringComparison.Ordinal) ||
               relative.Contains("/bin/", StringComparison.Ordinal) ||
               relative.Contains("/obj/", StringComparison.Ordinal);
    }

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
            "LOW_CONFIDENCE_LESSON_SIGNAL_TESTS_REPOSITORY_ROOT_NOT_FOUND");
    }
}
