namespace LLM.Example.Configuration;

public enum AiProvider
{
    Gemini,
    Ollama,
    OpenAI
}

public sealed record AiSettings
{
    public const string SectionName = "AiSettings";

    public AiProvider Provider { get; init; } = AiProvider.Gemini;
    public string ApiKey { get; init; } = string.Empty;
    public string Model { get; init; } = string.Empty;
    public string EmbeddingModel { get; init; } = string.Empty;
    public string? Endpoint { get; init; }

    public void EnsureValid()
    {
        Require(Model, nameof(Model));

        if (Provider != AiProvider.Ollama)
        {
            Require(ApiKey, nameof(ApiKey), $"Set it with: dotnet user-secrets set \"{SectionName}:{nameof(ApiKey)}\" <key>");
        }

        if (Provider != AiProvider.Gemini)
        {
            Require(Endpoint, nameof(Endpoint));
        }
    }

    private static void Require(string? value, string name, string? hint = null)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException($"{SectionName}:{name} is missing. {hint}".TrimEnd());
        }
    }
}
