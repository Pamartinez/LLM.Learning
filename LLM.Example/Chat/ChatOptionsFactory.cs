using Google.GenAI.Types;
using LLM.Example.Configuration;
using Microsoft.Extensions.AI;

namespace LLM.Example.Chat;

internal static class ChatOptionsFactory
{
    private const float DefaultTemperature = 0.2f;
    private const float MaxTemperature = 2f;
    private const int MaxOutputTokens = 500;

    public static ChatOptions Create(AiProvider provider, float? temperature, IList<AITool>? tools = null, int maxOutputTokens = MaxOutputTokens) => new()
    {
        Tools = tools,
        Temperature = float.Clamp(temperature ?? DefaultTemperature, 0f, MaxTemperature),
        MaxOutputTokens = maxOutputTokens,
        RawRepresentationFactory = RawRequestFor(provider)
    };

    private static Func<IChatClient, object>? RawRequestFor(AiProvider provider) => provider switch
    {
        AiProvider.Gemini => _ => LowThinking(),
        AiProvider.Ollama => _ => new OllamaSharp.Models.Chat.ChatRequest { Think = false },
        _ => null
    };

    private static GenerateContentConfig LowThinking() => new()
    {
        ThinkingConfig = new ThinkingConfig { ThinkingLevel = ThinkingLevel.Low }
    };
}
