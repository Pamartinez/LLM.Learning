namespace LLM.Example.Evals;

public record EvalResult(string Name, bool Passed, string Detail);

public class SuiteResult(string name, string description)
{
    public string Name { get; } = name;
    public string Description { get; } = description;
    public List<EvalResult> Cases { get; } = [];

    public string Summary { get; set; } = string.Empty;

    public int Passed => Cases.Count(c => c.Passed);
}
