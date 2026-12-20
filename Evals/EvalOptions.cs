using LLM.Example.Configuration;

namespace LLM.Example.Evals;

public class EvalOptions
{
    public const string Usage = """
        dotnet run --project Evals -- [options]
          --provider ollama|gemini|openai       model under test (default ollama)
          --suite all|retrieval|tools|safety|judge
          --model <name>   --embedding-model <name>
          --judge-provider ollama|gemini|openai   who grades the judge suite (default: same as --provider)
          --judge-model <name>
          --strict                              exit code 1 when any case fails
        """;

    public AiProvider Provider { get; private set; } = AiProvider.Ollama;
    public string Suite { get; private set; } = "all";
    public string? Model { get; private set; }
    public string? EmbeddingModel { get; private set; }
    public AiProvider? JudgeProvider { get; private set; }
    public string? JudgeModel { get; private set; }
    public bool Strict { get; private set; }

    public static EvalOptions Parse(string[] args)
    {
        var options = new EvalOptions();

        for (var i = 0; i < args.Length; i++)
        {
            var name = args[i];
            if (name == "--strict")
            {
                options.Strict = true;
                continue;
            }

            if (i + 1 >= args.Length)
            {
                throw new ArgumentException($"{name} needs a value.\n{Usage}");
            }

            var value = args[++i];
            switch (name)
            {
                case "--provider": options.Provider = Enum.Parse<AiProvider>(value, ignoreCase: true); break;
                case "--suite": options.Suite = value.ToLowerInvariant(); break;
                case "--model": options.Model = value; break;
                case "--embedding-model": options.EmbeddingModel = value; break;
                case "--judge-provider": options.JudgeProvider = Enum.Parse<AiProvider>(value, ignoreCase: true); break;
                case "--judge-model": options.JudgeModel = value; break;
                default: throw new ArgumentException($"Unknown option {name}.\n{Usage}");
            }
        }

        return options;
    }
}
