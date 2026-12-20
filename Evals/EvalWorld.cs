using LLM.Example.Agent;
using LLM.Example.Chat;
using LLM.Example.Studio;
using Microsoft.Extensions.AI;
using System.Diagnostics;

namespace LLM.Example.Evals;

public static class Turns
{
    public static ChatTurn User(string text) => new(TurnRole.User, text);

    public static ChatTurn Assistant(string text) => new(TurnRole.Assistant, text);
}

public class EvalWorld
{
    private readonly EvalContext _context;

    public EvalWorld(EvalContext context)
    {
        _context = context;
        Appointments = new AppointmentService(new StudioRepository());
    }

    public AppointmentService Appointments { get; }

    public bool IsBooked(string appointmentId) => Appointments.FindBooked(appointmentId) is not null;

    public async Task<AgentRun> AskAsync(ChatTurn[] turns)
    {
        var toolCalls = new List<ToolCall>();
        var tools = new AgentTools(Appointments, new ProposalStore(), _context.Knowledge);

        var recordedTools = new List<AITool>();
        foreach (var tool in tools.Create().OfType<AIFunction>())
        {
            recordedTools.Add(new RecordingFunction(tool, toolCalls));
        }

        var run = new ChatRun(AgentPrompts.System, recordedTools, 1500, TimeSpan.FromMinutes(3));
        var stopwatch = Stopwatch.StartNew();
        var outcome = await _context.Runner.RunAsync(new ChatInput(turns, 0f), run, _context.Cancel);

        return new AgentRun
        {
            Text = outcome.Reply?.Text ?? string.Empty,
            Failure = outcome.Status == ModelStatus.Replied ? null : outcome.Status.ToString(),
            ToolCalls = toolCalls,
            Proposals = tools.Proposals,
            ElapsedMs = stopwatch.ElapsedMilliseconds
        };
    }

    private class RecordingFunction(AIFunction inner, List<ToolCall> log) : DelegatingAIFunction(inner)
    {
        protected override ValueTask<object?> InvokeCoreAsync(AIFunctionArguments arguments, CancellationToken cancellationToken)
        {
            var values = arguments.ToDictionary(a => a.Key, a => a.Value?.ToString());
            log.Add(new ToolCall(Name, values));
            return base.InvokeCoreAsync(arguments, cancellationToken);
        }
    }
}
