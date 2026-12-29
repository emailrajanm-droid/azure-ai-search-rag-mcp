using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Server;

[McpServerToolType]
public class SearchEvaluationTools
{
    [McpServerTool(Name = "evaluate_troubleshooting_search")]
    [Description("Evaluates a batch of troubleshooting search cases. Use caseCount=1 to stay within clients' default request timeouts; run successive startIndex values to cover all 20 cases.")]
    public static async Task<string> Evaluate(
        SearchEvaluationService evaluationService,
        [Description("Zero-based index of the first evaluation case (0-19).")]
        int startIndex = 0,
        [Description("Number of cases to evaluate in this call. One case makes two Ollama chat calls.")]
        int caseCount = 1,
        CancellationToken ct = default) =>
        JsonSerializer.Serialize(
            await evaluationService.EvaluateAsync(startIndex, caseCount, ct));
}
