using LLM.Example.Configuration;
using Microsoft.Extensions.Configuration;

namespace LLM.Example.Evals.Core;

internal static class EvalSettings
{
    private const string UserSecretsId = "ba2eca97-7d96-4ca9-9f05-7a3c371d3dbf";

    public static AiSettings For(AiProvider provider, string? model, string? embeddingModel)
    {
        var secrets = new ConfigurationBuilder().AddUserSecrets(UserSecretsId).Build();
        var defaults = Defaults(provider);

        var settings = defaults with
        {
            ApiKey = provider == AiProvider.Ollama ? string.Empty : secrets[$"{AiSettings.SectionName}:ApiKey"] ?? string.Empty,
            Model = model ?? defaults.Model,
            EmbeddingModel = embeddingModel ?? defaults.EmbeddingModel
        };

        settings.EnsureValid();
        return settings;
    }

    private static AiSettings Defaults(AiProvider provider) => provider switch
    {
        AiProvider.Ollama => new AiSettings
        {
            Provider = provider,
            Endpoint = "http://localhost:11434",
            Model = "qwen3:8b",
            EmbeddingModel = "nomic-embed-text"
        },
        AiProvider.Gemini => new AiSettings
        {
            Provider = provider,
            Model = "gemini-3.6-flash",
            EmbeddingModel = "gemini-embedding-001"
        },
        _ => throw new ArgumentException($"Pass --model and set {AiSettings.SectionName} in user-secrets for {provider}; no defaults exist.")
    };
}
