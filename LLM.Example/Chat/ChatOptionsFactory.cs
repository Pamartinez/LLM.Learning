using Google.GenAI.Types;
using LLM.Example.Configuration;
using Microsoft.Extensions.AI;

namespace LLM.Example.Chat;

internal static class ChatOptionsFactory
{
    private const float DefaultTemperature = 0.2f;
    private const float MaxTemperature = 2f;
    private const int MaxOutputTokens = 500;

    public static ChatOptions Create(AiProvider provider, float? temperature, IList<AITool>? tools = null, int maxOutputTokens = MaxOutputTokens)
    {
        var options = new ChatOptions
        {
            Tools = tools,
            Temperature = float.Clamp(temperature ?? DefaultTemperature, 0f, MaxTemperature),
            MaxOutputTokens = maxOutputTokens
        };

        if (provider == AiProvider.Gemini)
        {
            options.RawRepresentationFactory = _ => new GenerateContentConfig
            {
                ThinkingConfig = new ThinkingConfig { ThinkingLevel = ThinkingLevel.Low }
            };
        }
        else if (provider == AiProvider.Ollama)
        {
            options.RawRepresentationFactory = _ => new OllamaSharp.Models.Chat.ChatRequest { Think = false };
        }

        return options;
    }
}
