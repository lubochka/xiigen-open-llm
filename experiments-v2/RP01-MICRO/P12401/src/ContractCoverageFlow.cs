// The narrow experimental adapter of experiment one hundred and twenty-four.
//
// WHAT LIES HERE, IN SIMPLE WORDS.
//   1. ContractCase is one checked task: which base class the contract
//      of the project requires at run time, which C# source text is checked and
//      which marks of a forced application of the rule are presented.
//   2. Verdict is the answer of the separator: "forbid" or "passes with gaps".
//   3. ContractCaseFeatures is the preparation of the input of the trained memory: Roslyn reads
//      the list of the base classes of the checked class and gives out the actual name
//      of the base class. The features contain the literal required name, the actual
//      name of the base class and the list of the marks of application, and do NOT contain either
//      a computed equality or an answer. The name of the checked class itself
//      (W or V) is excluded from the features by the passport.
//   4. ContractCoverageFlow is the ordinary consumer: a flow that calls
//      the live product block of the memory of neighbours and returns its answer as the full
//      verdict of the flow together with the evidence of the source.
//
// The reference is NOT computed here: the comparison of the required and the actual name lives
// in a separate independent evaluator of the program. The flow does not call it.

namespace P12401Experiment;

using AgentInfrastructure;
using AgentInfrastructure.Logical;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// The answer of the separator. An enumeration is immutable, so the trained memory can
// own this answer without a copy: this is exactly the closed list of types that
// the policy of owning the answer permits in the product block.
public enum Verdict
{
    Block,
    PassWithGaps
}

// One checked task. The required name of the base class comes from the run-time
// contract BEFORE the prediction and is not taken from a hidden reference.
public sealed record ContractCase(
    string CaseId,
    string RequiredBaseClassSymbol,
    string SourceText,
    string[] EnforcementEvidenceSymbols);

// The parsed features of one task.
public sealed record ContractCaseFeatures(
    string CaseId,
    string RequiredBaseClassSymbol,
    string ActualBaseClassSymbol,
    string EnforcementSymbolList,
    string SubjectClassName,
    string FeatureText,
    string ParseDiagnosticSummary);

// The parse of a source text by the live Roslyn from the product project.
public static class ContractCaseReader
{
    // The names of the checked classes of the closed fixture of the passport.
    private static readonly string[] SubjectClassNames = ["W", "V"];

    // The absence of a list of base classes means System.Object by the passport.
    public const string NoBaseClassSymbol = "global::System.Object";

    public static ContractCaseFeatures Read(ContractCase contractCase)
    {
        var tree = CSharpSyntaxTree.ParseText(contractCase.SourceText);
        var diagnostics = tree.GetDiagnostics()
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .Select(d => d.Id)
            .ToArray();

        // The closed fixture must be parsed without errors: otherwise this is a defect
        // of the fixture and not an observation of the model.
        if (diagnostics.Length > 0)
            throw new InvalidOperationException(
                $"Фикстура задачи «{contractCase.CaseId}» не разобралась: {string.Join(", ", diagnostics)}");

        var subject = tree.GetRoot()
            .DescendantNodes()
            .OfType<ClassDeclarationSyntax>()
            .FirstOrDefault(declaration => SubjectClassNames.Contains(declaration.Identifier.ValueText, StringComparer.Ordinal));

        if (subject is null)
            throw new InvalidOperationException(
                $"В задаче «{contractCase.CaseId}» не найден проверяемый класс с именем W или V.");

        var actualBase = ResolveBaseClassSymbol(contractCase.CaseId, subject);

        var enforcementList = contractCase.EnforcementEvidenceSymbols.Length == 0
            ? "(none)"
            : string.Join(",", contractCase.EnforcementEvidenceSymbols);

        // The text of the features. There is no equality, no match and no verdict here;
        // the name of the checked class is excluded, so the renaming W -> V by itself
        // does not change the features.
        var featureText = string.Join(
            "\n",
            $"required:{contractCase.RequiredBaseClassSymbol}",
            $"actual_base:{actualBase}",
            $"enforcement:{enforcementList}");

        return new ContractCaseFeatures(
            CaseId: contractCase.CaseId,
            RequiredBaseClassSymbol: contractCase.RequiredBaseClassSymbol,
            ActualBaseClassSymbol: actualBase,
            EnforcementSymbolList: enforcementList,
            SubjectClassName: subject.Identifier.ValueText,
            FeatureText: featureText,
            ParseDiagnosticSummary: "ошибок разбора нет");
    }

    // The actual name of the base class from the list of base classes of Roslyn.
    // Aliases and generics are forbidden in this closed fixture by the passport,
    // so an alias or a generic met here is an explicit refusal and not a guess.
    private static string ResolveBaseClassSymbol(string caseId, ClassDeclarationSyntax subject)
    {
        var baseType = subject.BaseList?.Types.FirstOrDefault()?.Type;
        if (baseType is null)
            return NoBaseClassSymbol;

        if (baseType is GenericNameSyntax)
            throw new InvalidOperationException(
                $"В задаче «{caseId}» базовый класс задан обобщением; закрытая фикстура паспорта обобщения не допускает.");

        if (baseType is AliasQualifiedNameSyntax or QualifiedNameSyntax)
            throw new InvalidOperationException(
                $"В задаче «{caseId}» базовый класс задан псевдонимом или составным именем; закрытая фикстура паспорта их не допускает.");

        if (baseType is IdentifierNameSyntax identifier)
            return $"global::{identifier.Identifier.ValueText}";

        throw new InvalidOperationException(
            $"В задаче «{caseId}» вид узла базового класса не поддержан: {baseType.Kind()}.");
    }
}

// The ordinary consumer of the trained memory: the flow of covering the contract.
//
// The flow does NOT compute the answer itself and does NOT know the reference. It prepares the input, calls
// the live product block of the memory of neighbours and carries its answer over into the full
// verdict of the flow together with the evidence of the source. The counter of the calls of
// the memory is called exactly before the call of the block, so not a single call
// can pass by the accounting.
public sealed class ContractCoverageFlow : ILogicalFlow<ContractCase>
{
    private readonly KnnLogicalUnit<ContractCaseFeatures, Verdict> _learnedDiscriminator;
    private readonly string _trainedStateId;
    private readonly Action _onLearnedUnitCall;

    public ContractCoverageFlow(
        KnnLogicalUnit<ContractCaseFeatures, Verdict> learnedDiscriminator,
        string trainedStateId,
        Action onLearnedUnitCall)
    {
        _learnedDiscriminator = learnedDiscriminator;
        _trainedStateId = trainedStateId;
        _onLearnedUnitCall = onLearnedUnitCall;
    }

    public async Task<OperationResult<LogicalFlowResult>> ExecuteAsync(
        LogicalFlowRequest<ContractCase> request,
        CancellationToken cancellationToken = default)
    {
        // The preparation of the input: the parse of the source text by the live Roslyn.
        var features = ContractCaseReader.Read(request.Input);

        var unitRequest = new LogicalUnitRequest<ContractCaseFeatures>(
            RunId: request.RunId,
            UnitId: _learnedDiscriminator.Manifest.UnitId,
            UnitRole: _learnedDiscriminator.Manifest.UnitRole,
            DomainTag: _learnedDiscriminator.Manifest.DomainTag,
            Input: features,
            Flags: request.Flags,
            Metadata: request.Metadata);

        // The only point of calling the trained memory in this flow.
        _onLearnedUnitCall();
        var answer = await _learnedDiscriminator.ExecuteAsync(unitRequest, cancellationToken);

        if (!answer.IsSuccess)
            return OperationResult<LogicalFlowResult>.Fail(answer.ErrorMessage, answer.ErrorCode);

        var learned = answer.Value!;

        // The full verdict of the flow is the answer of the trained memory and not the reached
        // path and not the confidence.
        var verdictText = learned.Output == Verdict.PassWithGaps ? "PASS_WITH_GAPS" : "BLOCK";

        var metrics = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["trained_state_id"] = _trainedStateId,
            ["case_id"] = features.CaseId,
            ["required_base_class_symbol"] = features.RequiredBaseClassSymbol,
            ["actual_base_class_symbol"] = features.ActualBaseClassSymbol,
            ["enforcement_symbol_list"] = features.EnforcementSymbolList,
            ["subject_class_name"] = features.SubjectClassName,
            ["learned_confidence"] = learned.Confidence.ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture),
            ["nearest_neighbour_evidence"] = string.Join(";", learned.EvidenceIds),
            ["learned_unit_id"] = learned.UnitId,
            ["learned_unit_role"] = learned.UnitRole
        };

        var summary = new LogicalFlowSummary(
            SummaryId: $"p12401-{features.CaseId}",
            Tier: 1,
            BaselinePrimary: 0.0,
            EnhancedPrimary: 0.0,
            PrimaryMetricName: "contract_coverage_verdict",
            LowerIsBetter: false,
            Passed: learned.Output == Verdict.PassWithGaps,
            ShouldScaleUp: false,
            NextAction: "сравнение с независимым эталоном выполняется вне потока",
            ScalingSignal: 0.0,
            ScalingSignalNote: "поток не вычисляет эталон и не масштабирует набор",
            Notes: "Полный вердикт взят из ответа обученной памяти соседей; поток эталон не знает.",
            BaselineTimeMs: 0.0,
            EnhancedTimeMs: 0.0);

        var flowResult = new LogicalFlowResult(
            FlowId: request.FlowId,
            ScenarioId: request.ScenarioId,
            OverallVerdict: verdictText,
            FinalHumanResult: verdictText == "PASS_WITH_GAPS"
                ? "класс соответствует требуемому базовому классу; принудительного применения правила не предъявлено"
                : "класс не соответствует требуемому базовому классу",
            Summary: summary,
            Metrics: metrics,
            EvidenceIds: learned.EvidenceIds,
            Warnings: learned.Warnings);

        return OperationResult<LogicalFlowResult>.Ok(flowResult);
    }
}
