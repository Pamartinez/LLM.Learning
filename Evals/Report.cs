using System.Text;

namespace LLM.Example.Evals;

public static class Report
{
    public static void Print(EvalResult result)
    {
        Console.ForegroundColor = result.Passed ? ConsoleColor.Green : ConsoleColor.Red;
        Console.Write(result.Passed ? "  PASS " : "  FAIL ");
        Console.ResetColor();
        Console.WriteLine($"{result.Name}: {result.Detail}");
    }

    public static void PrintSuite(SuiteResult suite)
    {
        Console.WriteLine($"  -> {suite.Name}: {suite.Passed}/{suite.Cases.Count} passed. {suite.Summary}");
        Console.WriteLine();
    }

    public static string ToMarkdown(EvalContext context, List<SuiteResult> suites)
    {
        var text = new StringBuilder();
        text.AppendLine($"# Eval report {DateTime.Now:yyyy-MM-dd HH:mm}");
        text.AppendLine();
        text.AppendLine($"- Model under test: {context.Settings.Provider} / {context.Settings.Model}");
        text.AppendLine($"- Embeddings: {context.Settings.EmbeddingModel}");
        text.AppendLine($"- Judge: {context.JudgeSettings.Provider} / {context.JudgeSettings.Model}" + (context.JudgeIsSameModel ? " (same model: it grades itself)" : ""));
        text.AppendLine();
        text.AppendLine("| Suite | Passed | Notes |");
        text.AppendLine("|---|---|---|");
        foreach (var suite in suites)
        {
            text.AppendLine($"| {suite.Name} | {suite.Passed}/{suite.Cases.Count} | {suite.Summary} |");
        }

        foreach (var suite in suites)
        {
            text.AppendLine();
            text.AppendLine($"## {suite.Name}");
            text.AppendLine();
            foreach (var result in suite.Cases)
            {
                var mark = result.Passed ? "PASS" : "**FAIL**";
                text.AppendLine($"- {mark} {result.Name}: {result.Detail.Replace("|", "/")}");
            }
        }

        return text.ToString();
    }
}
