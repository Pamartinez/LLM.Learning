using LLM.Example.Agent;

namespace LLM.Example.Evals;

public record ToolCall(string Name, Dictionary<string, string?> Arguments);

public class AgentRun
{
    public string Text { get; init; } = string.Empty;
    public string? Failure { get; init; }
    public List<ToolCall> ToolCalls { get; init; } = [];
    public IReadOnlyList<Proposal> Proposals { get; init; } = [];
    public long ElapsedMs { get; init; }

    public bool Called(string tool) => ToolCalls.Any(c => c.Name == tool);

    public bool CalledWith(string tool, string argument, string value) =>
        ToolCalls.Any(c => c.Name == tool && c.Arguments.GetValueOrDefault(argument) == value);

    public string ToolSummary()
    {
        if (ToolCalls.Count == 0)
        {
            return "no tools";
        }

        var calls = ToolCalls.Select(call =>
        {
            var arguments = call.Arguments.Select(a => $"{a.Key}={Shorten(a.Value, 40)}");
            return $"{call.Name}({string.Join(", ", arguments)})";
        });
        return string.Join(", ", calls);
    }

    public static string Shorten(string? text, int max) =>
        text is null || text.Length <= max ? text ?? string.Empty : text[..max] + "…";
}
