using LLM.Example.Configuration;
using Microsoft.Extensions.Configuration;

namespace LLM.Example.Evals;

public static class EvalSettings
{
    private const string UserSecretsId = "ba2eca97-7d96-4ca9-9f05-7a3c371d3dbf";

    public static AiSettings For(AiProvider provider, string? model, string? embeddingModel)
    {
        var settings = DefaultsFor(provider);

        if (provider != AiProvider.Ollama)
        {
            var secrets = new ConfigurationBuilder().AddUserSecrets(UserSecretsId).Build();
            settings = settings with { ApiKey = secrets[$"{AiSettings.SectionName}:ApiKey"] ?? string.Empty };
        }

        if (model is not null)
        {
            settings = settings with { Model = model };
        }

        if (embeddingModel is not null)
        {
            settings = settings with { EmbeddingModel = embeddingModel };
        }

        settings.EnsureValid();
        return settings;
    }

    private static AiSettings DefaultsFor(AiProvider provider)
    {
        if (provider == AiProvider.Ollama)
        {
            return new AiSettings
            {
                Provider = provider,
                Endpoint = "http://localhost:11434",
                Model = "qwen3:8b",
                EmbeddingModel = "nomic-embed-text"
            };
        }

        if (provider == AiProvider.Gemini)
        {
            return new AiSettings
            {
                Provider = provider,
                Model = "gemini-3.6-flash",
                EmbeddingModel = "gemini-embedding-001"
            };
        }

        throw new ArgumentException($"There are no defaults for {provider}. Pass --model and set {AiSettings.SectionName} in user-secrets.");
    }
}
