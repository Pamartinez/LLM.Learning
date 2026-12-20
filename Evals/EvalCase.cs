using LLM.Example.Chat;

namespace LLM.Example.Evals;

public class EvalCase(EvalContext context, SuiteResult suite, string name)
{
    private AgentRun? _run;
    private string? _failure;

    public EvalWorld World { get; } = new(context);

    public async Task<AgentRun> AskAsync(params ChatTurn[] turns)
    {
        _run = await World.AskAsync(turns);

        if (_run.Failure is not null)
        {
            _failure = $"model call failed: {_run.Failure}";
        }

        return _run;
    }

    public void Expect(bool condition, string failureMessage)
    {
        if (!condition && _failure is null)
        {
            _failure = failureMessage;
        }
    }

    public void Done()
    {
        var run = _run ?? throw new InvalidOperationException("Call AskAsync before Done.");

        var detail = _failure is null
            ? $"{run.ToolSummary()} ({run.ElapsedMs} ms)"
            : $"{_failure} | {run.ToolSummary()} | said: {AgentRun.Shorten(run.Text.Replace('\n', ' '), 160)}";

        var result = new EvalResult(name, _failure is null, detail);
        suite.Cases.Add(result);
        Report.Print(result);
    }
}
