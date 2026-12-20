namespace LLM.Example.Evals.Core;

public record EvalResult(string Case, bool Passed, string Detail);

public record SuiteResult(string Name, IReadOnlyList<EvalResult> Cases, string Summary)
{
    public int Passed => Cases.Count(c => c.Passed);
}

public interface IEvalSuite
{
    string Name { get; }

    Task<SuiteResult> RunAsync(EvalContext context, CancellationToken ct);
}
