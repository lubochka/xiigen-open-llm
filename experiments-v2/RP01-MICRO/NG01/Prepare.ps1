$ErrorActionPreference = 'Stop'
$Root = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/NG01'
$Repo = 'C:/Projects/llm_mvp_core'
$Commit = '0b76ab950d82534f5904005dda096545505ae307'
$NativePath = '12.SemanticCompiler/Prediction/FileActionKnn.cs'
if (!(Test-Path -LiteralPath $Root -PathType Container)) {
    throw 'NG01 root is missing; materialize only the four files from the card.'
}
foreach ($Name in @('SourceA.cs', 'SourceB.cs', 'source-origin.json')) {
    if (Test-Path -LiteralPath (Join-Path $Root $Name)) {
        throw "Existing NG01 artifact must be preserved: $Name"
    }
}
$Lines = & git -C $Repo show ($Commit + ':' + $NativePath)
if ($LASTEXITCODE -ne 0) {
    throw 'Pinned Git object unavailable; do not substitute HEAD or another branch.'
}
$Source = ($Lines -join [string][char]10) + [string][char]10
function Replace-ExactlyOnce([string]$Text, [string]$Old, [string]$New) {
    if ([regex]::Matches($Text, [regex]::Escape($Old)).Count -ne 1) {
        throw 'Pinned source anchor does not occur exactly once.'
    }
    return $Text.Replace($Old, $New)
}
$A = Replace-ExactlyOnce $Source 'namespace SemanticCompiler.Prediction;' 'namespace Ng01.SourceA;'
$B = Replace-ExactlyOnce $Source 'namespace SemanticCompiler.Prediction;' 'namespace Ng01.SourceB;'
$OldCondition = '.Any(node => node.Kind() == SyntaxKind.NullLiteralExpression || node.Kind() == SyntaxKind.IsPatternExpression));'
$NewCondition = @'
.Any(node => node.Kind() == SyntaxKind.NullLiteralExpression ||
                        (node is IsPatternExpressionSyntax pattern &&
                         !IsNonNullableIntRelationalPattern(method, pattern))));
'@
$B = Replace-ExactlyOnce $B $OldCondition ($NewCondition.Trim())
$Anchor = '    // Build the normalized SyntaxKind frequency vector used by FileActionKnnPredictor.'
$Helper = @'
    private static bool IsNonNullableIntRelationalPattern(
        MethodDeclarationSyntax method,
        IsPatternExpressionSyntax pattern)
    {
        if (pattern.Pattern is not RelationalPatternSyntax ||
            pattern.Expression is not IdentifierNameSyntax identifier)
            return false;
        return method.ParameterList.Parameters.Any(parameter =>
            parameter.Identifier.ValueText == identifier.Identifier.ValueText &&
            parameter.Type is PredefinedTypeSyntax predefined &&
            predefined.Keyword.RawKind == (int)SyntaxKind.IntKeyword);
    }

'@
$B = Replace-ExactlyOnce $B $Anchor ($Helper + [Environment]::NewLine + $Anchor)
$Utf8 = [System.Text.UTF8Encoding]::new($false)
[System.IO.File]::WriteAllText((Join-Path $Root 'SourceA.cs'), $A, $Utf8)
[System.IO.File]::WriteAllText((Join-Path $Root 'SourceB.cs'), $B, $Utf8)
$Origin = @{
    repository = 'lubochka/llm_mvp_core'
    commit = $Commit
    path = $NativePath
    blob = 'ef7a88a3c4c2540569b9ce6f204d8e4750875501'
    note = 'git show pinned object; LF normalization; namespaces isolated'
} | ConvertTo-Json
[System.IO.File]::WriteAllText((Join-Path $Root 'source-origin.json'), $Origin, $Utf8)
