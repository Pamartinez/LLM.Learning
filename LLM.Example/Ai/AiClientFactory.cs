using Google.GenAI;
using LLM.Example.Configuration;
using Microsoft.Extensions.AI;
using OllamaSharp;
using OpenAI;
using System.ClientModel;

namespace LLM.Example.Ai;

public static class AiClientFactory
{
    public static IChatClient CreateChatClient(AiSettings settings) => settings.Provider switch
    {
        AiProvider.Gemini => new Client(apiKey: settings.ApiKey).AsIChatClient(settings.Model),
        AiProvider.Ollama => new OllamaApiClient(new Uri(settings.Endpoint!), settings.Model),
        AiProvider.OpenAI => CreateOpenAiClient(settings).GetChatClient(settings.Model).AsIChatClient(),
        _ => throw UnsupportedProvider(settings)
    };

    public static IEmbeddingGenerator<string, Embedding<float>> CreateEmbeddingGenerator(AiSettings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.EmbeddingModel))
        {
            throw new InvalidOperationException($"{AiSettings.SectionName}:{nameof(AiSettings.EmbeddingModel)} is missing.");
        }

        return settings.Provider switch
        {
            AiProvider.Gemini => new Client(apiKey: settings.ApiKey).AsIEmbeddingGenerator(settings.EmbeddingModel),
            AiProvider.Ollama => new OllamaApiClient(new Uri(settings.Endpoint!), settings.EmbeddingModel),
            AiProvider.OpenAI => CreateOpenAiClient(settings).GetEmbeddingClient(settings.EmbeddingModel).AsIEmbeddingGenerator(),
            _ => throw UnsupportedProvider(settings)
        };
    }

    private static OpenAIClient CreateOpenAiClient(AiSettings settings) =>
        new(new ApiKeyCredential(settings.ApiKey), new OpenAIClientOptions { Endpoint = new Uri(settings.Endpoint!) });

    private static NotSupportedException UnsupportedProvider(AiSettings settings) =>
        new($"AI provider '{settings.Provider}' is not supported.");
}
