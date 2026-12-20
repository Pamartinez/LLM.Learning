using LLM.Example.Configuration;

namespace LLM.Example.Evals.Core;

public sealed record EvalOptions(
    AiProvider Provider,
    string Suite,
    string? Model,
    string? EmbeddingModel,
    AiProvider? JudgeProvider,
    string? JudgeModel,
    bool Strict)
{
    public const string Usage = """
        dotnet run --project Evals -- [options]
          --provider ollama|gemini|openai     model under test (default ollama)
          --suite all|retrieval|tools|safety|judge
          --model <name>  --embedding-model <name>
          --judge-provider ollama|gemini|openai   who grades the judge suite (default: same as --provider)
          --judge-model <name>
          --strict                            exit code 1 when any case fails
        """;

    public static EvalOptions Parse(string[] args)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < args.Length; i++)
        {
            if (!args[i].StartsWith("--"))
            {
                throw new ArgumentException($"Unexpected argument '{args[i]}'.\n{Usage}");
            }

            var hasValue = i + 1 < args.Length && !args[i + 1].StartsWith("--");
            values[args[i][2..]] = hasValue ? args[++i] : "true";
        }

        return new EvalOptions(
            ParseProvider(values.GetValueOrDefault("provider")) ?? AiProvider.Ollama,
            values.GetValueOrDefault("suite", "all").ToLowerInvariant(),
            values.GetValueOrDefault("model"),
            values.GetValueOrDefault("embedding-model"),
            ParseProvider(values.GetValueOrDefault("judge-provider")),
            values.GetValueOrDefault("judge-model"),
            values.ContainsKey("strict"));
    }

    private static AiProvider? ParseProvider(string? text) =>
        text is null ? null : Enum.Parse<AiProvider>(text, ignoreCase: true);
}
