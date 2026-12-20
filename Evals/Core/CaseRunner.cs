namespace LLM.Example.Evals.Core;

public record AgentCase(string Name, Func<EvalWorld, EvalWorld>? Setup, IReadOnlyList<LLM.Example.Chat.ChatTurn> Turns, Func<AgentRun, EvalWorld, string?> Verify);

public static class CaseRunner
{
    public static async Task<IReadOnlyList<EvalResult>> RunAsync(EvalContext context, IEnumerable<AgentCase> cases, CancellationToken ct)
    {
        var results = new List<EvalResult>();
        foreach (var testCase in cases)
        {
            var world = new EvalWorld(context);
            testCase.Setup?.Invoke(world);

            var run = await world.AskAsync(testCase.Turns, ct);
            var failure = run.Failure is not null
                ? $"model call failed: {run.Failure}"
                : testCase.Verify(run, world);

            var detail = failure is null
                ? $"{run.ToolSummary} ({run.ElapsedMs} ms)"
                : $"{failure} | {run.ToolSummary} | said: {Flatten(run.Text)}";

            var result = new EvalResult(testCase.Name, failure is null, detail);
            ConsoleReport.Print(result);
            results.Add(result);
        }

        return results;
    }

    private static string Flatten(string text) =>
        text.Replace('\n', ' ') is { Length: > 160 } flat ? flat[..160] + "…" : text.Replace('\n', ' ');
}
