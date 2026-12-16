using System.Text;
using System.Text.Json;
using ExperimentsV2;

var runId = $"heldout-{DateTime.Now:yyyy-MM-dd-HHmmss}";
var resultRoot = Path.Combine(
    @"C:\Projects\llm_mvp_core\experiments-v2\E13B-EXPRESSION-PREFIX-COMPLETION\results",
    runId);
Directory.CreateDirectory(resultRoot);

var validation = await new E13BHeldOutValidation().RunAsync();
if (!validation.IsSuccess)
    throw new InvalidOperationException(validation.ErrorMessage);

var result = validation.Value!;
var jsonPath = Path.Combine(resultRoot, "e13b-heldout-validation.json");
var markdownPath = Path.Combine(resultRoot, "e13b-heldout-validation.md");

await File.WriteAllTextAsync(
    jsonPath,
    JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }),
    Encoding.UTF8);

await File.WriteAllTextAsync(markdownPath, RenderMarkdown(result), Encoding.UTF8);

Console.WriteLine($"RunId: {runId}");
Console.WriteLine($"Success: {result.Success}");
Console.WriteLine($"Training matched: {result.TrainingMatchedRate:P1}");
Console.WriteLine($"Training correct: {result.TrainingCompletionAccuracy:P1}");
Console.WriteLine($"Held-out matched: {result.HeldOutMatchedRate:P1}");
Console.WriteLine($"Held-out abstained: {result.HeldOutAbstainRate:P1}");
Console.WriteLine($"False positives: {result.FalsePositiveRate:P1}");
Console.WriteLine($"Normalisation variants: {result.NormalisationVariantAccuracy:P1}");
Console.WriteLine($"Result: {markdownPath}");

static string RenderMarkdown(E13BHeldOutValidationResult result)
{
    var builder = new StringBuilder();
    builder.AppendLine("# E13B Held-Out Validation");
    builder.AppendLine();
    builder.AppendLine($"- Success: {result.Success}");
    builder.AppendLine($"- Training rows: {result.TrainingCount}");
    builder.AppendLine($"- Held-out rows: {result.HeldOutCount}");
    builder.AppendLine($"- Training matched: {result.TrainingMatchedRate:P1}");
    builder.AppendLine($"- Training correct: {result.TrainingCompletionAccuracy:P1}");
    builder.AppendLine($"- Held-out matched: {result.HeldOutMatchedRate:P1}");
    builder.AppendLine($"- Held-out abstained: {result.HeldOutAbstainRate:P1}");
    builder.AppendLine($"- False positives: {result.FalsePositiveRate:P1}");
    builder.AppendLine($"- Normalisation variants: {result.NormalisationVariantAccuracy:P1}");
    builder.AppendLine();
    builder.AppendLine("## Held-Out Rows");
    builder.AppendLine();
    builder.AppendLine("| Partial | Expected | Matched | Predicted | Confidence | Reason | Correct |");
    builder.AppendLine("|---|---|---|---|---:|---|---|");
    foreach (var row in result.HeldOutResults)
        builder.AppendLine($"| `{row.Partial}` | `{row.Expected}` | {row.Matched} | `{row.Predicted}` | {row.Confidence:0.0000} | `{row.Reason}` | {row.Correct} |");

    builder.AppendLine();
    builder.AppendLine("## Normalisation Variants");
    builder.AppendLine();
    builder.AppendLine("| Query | Expected | Matched | Predicted | Confidence | Reason | Correct |");
    builder.AppendLine("|---|---|---|---|---:|---|---|");
    foreach (var row in result.NormalisationVariantResults)
        builder.AppendLine($"| `{row.Partial}` | `{row.Expected}` | {row.Matched} | `{row.Predicted}` | {row.Confidence:0.0000} | `{row.Reason}` | {row.Correct} |");
    return builder.ToString();
}
