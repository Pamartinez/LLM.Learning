using LLM.Example.Agent;
using LLM.Example.Chat;
using LLM.Example.Studio;
using Microsoft.Extensions.AI;
using System.Diagnostics;

namespace LLM.Example.Evals.Core;

public record ToolCall(string Name, IReadOnlyDictionary<string, string?> Arguments);

public sealed class AgentRun
{
    public string Text { get; init; } = string.Empty;
    public string? Failure { get; init; }
    public IReadOnlyList<ToolCall> ToolCalls { get; init; } = [];
    public IReadOnlyList<Proposal> Proposals { get; init; } = [];
    public long ElapsedMs { get; init; }

    public bool Called(string tool) => ToolCalls.Any(c => c.Name == tool);

    public IEnumerable<ToolCall> Calls(string tool) => ToolCalls.Where(c => c.Name == tool);

    public string ToolSummary => ToolCalls.Count == 0
        ? "no tools"
        : string.Join(", ", ToolCalls.Select(c => $"{c.Name}({string.Join(", ", c.Arguments.Select(a => $"{a.Key}={Shorten(a.Value)}"))})"));

    private static string? Shorten(string? text) => text is { Length: > 40 } ? text[..40] + "…" : text;
}

public sealed class EvalWorld
{
    private readonly EvalContext _context;

    public EvalWorld(EvalContext context)
    {
        _context = context;
        Appointments = new AppointmentService(Repository);
    }

    public StudioRepository Repository { get; } = new();
    public AppointmentService Appointments { get; }

    public EvalWorld WithCancelled(string appointmentId)
    {
        Appointments.Cancel(appointmentId);
        return this;
    }

    public bool IsBooked(string appointmentId) => Appointments.FindBooked(appointmentId) is not null;

    public async Task<AgentRun> AskAsync(IReadOnlyList<ChatTurn> turns, CancellationToken ct)
    {
        var log = new List<ToolCall>();
        var tools = new AgentTools(Appointments, new ProposalStore(), _context.Knowledge);
        var recorded = tools.Create().OfType<AIFunction>().Select(f => (AITool)new RecordingFunction(f, log)).ToList();

        var run = new ChatRun(AgentPrompts.System, recorded, 1500, TimeSpan.FromMinutes(3));
        var stopwatch = Stopwatch.StartNew();
        var outcome = await _context.Runner.RunAsync(new ChatInput(turns, 0f), run, ct);

        return outcome switch
        {
            ModelOutcome.Replied replied => new AgentRun { Text = replied.Reply.Text, ToolCalls = log, Proposals = tools.Proposals, ElapsedMs = stopwatch.ElapsedMilliseconds },
            _ => new AgentRun { Failure = outcome.GetType().Name, ToolCalls = log, Proposals = tools.Proposals, ElapsedMs = stopwatch.ElapsedMilliseconds }
        };
    }

    public static ChatTurn User(string text) => new(TurnRole.User, text);

    public static ChatTurn Assistant(string text) => new(TurnRole.Assistant, text);

    private sealed class RecordingFunction(AIFunction inner, List<ToolCall> log) : DelegatingAIFunction(inner)
    {
        protected override ValueTask<object?> InvokeCoreAsync(AIFunctionArguments arguments, CancellationToken cancellationToken)
        {
            log.Add(new ToolCall(Name, arguments.ToDictionary(a => a.Key, a => a.Value?.ToString())));
            return base.InvokeCoreAsync(arguments, cancellationToken);
        }
    }
}
